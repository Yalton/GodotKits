#!/usr/bin/env bash
# Verify the whole module library.
#
# Three checks, in increasing order of what they prove:
#
#   1. Gates      — every module's demo smoke harness exits 0.
#   2. Coupling   — no module's C# source references another module's namespace.
#   3. Assembly   — every module's sources compile together against Godot/System
#                   alone, i.e. nothing reaches out to a host project or addon.
#
# Check 3 CANNOT prove the absence of cross-module coupling: compiling everything
# into one assembly makes all modules mutually visible, so a reference between two
# of them would still build. That is exactly what check 2 is for. Run both.
#
# This lives in the repo rather than being re-typed into each wave's plan, because
# the re-typed version shipped two defects: a flat copy that clobbered the shared
# Log.cs basenames (producing CS0103 errors that looked like coupling violations),
# and no handling for BuildIdKit's build-time generated source.
#
# Usage:  tools/verify-library.sh [--gates-only | --no-gates]
# Exit:   0 if every requested check passes, 1 otherwise.

set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
cd "$ROOT"

RUN_GATES=1
RUN_STATIC=1
case "${1:-}" in
  --gates-only) RUN_STATIC=0 ;;
  --no-gates)   RUN_GATES=0 ;;
  "")           ;;
  *) echo "usage: $0 [--gates-only | --no-gates]" >&2; exit 2 ;;
esac

# Discover modules rather than hardcoding a list, so a new wave needs no edit here.
mapfile -t KITS < <(find . -maxdepth 1 -type d -name '*Kit' -printf '%f\n' | sort)
if [ ${#KITS[@]} -eq 0 ]; then
  echo "no *Kit modules found in $ROOT" >&2
  exit 1
fi

FAILED=0

# ---------------------------------------------------------------- 1. gates
if [ "$RUN_GATES" -eq 1 ]; then
  echo "=== Gates (${#KITS[@]} modules) ==="
  TOTAL=0
  for m in "${KITS[@]}"; do
    printf '%-18s ' "$m"
    if [ ! -d "$m.demo" ]; then
      echo "NO DEMO"; FAILED=1; continue
    fi
    # Build before running. Godot loads the game assembly by name; if it is
    # missing (a fresh clone has no bin/) every C# script fails to instantiate
    # and the smoke run HANGS rather than failing, so an unbuilt module burns
    # the full timeout and reports nothing useful. Incremental builds are cheap.
    if ! build=$( cd "$m.demo" && dotnet build 2>&1 ); then
      echo "BUILD FAILED"
      printf '%s\n' "$build" | grep -E "error" | head -5 | sed 's/^/    /'
      FAILED=1; continue
    fi
    # Capture output and exit code separately — piping the run through grep/tail
    # would return the pipe's status, not Godot's.
    out=$( cd "$m.demo" && timeout 300 godot --headless --path . -- --smoke 2>&1 )
    rc=$?
    summary=$(printf '%s\n' "$out" | grep -o 'SMOKE-SUMMARY: [0-9]*/[0-9]*' | tail -1)
    passed=$(printf '%s\n' "$summary" | grep -oE '[0-9]+/' | tr -d '/')
    TOTAL=$(( TOTAL + ${passed:-0} ))
    if [ "$rc" -eq 0 ] && [ -n "$summary" ]; then
      echo "$summary  exit=0"
    else
      echo "${summary:-NO SUMMARY}  exit=$rc  <-- FAIL"
      FAILED=1
    fi
  done
  echo "--- $TOTAL assertions across ${#KITS[@]} modules"
  echo
fi

if [ "$RUN_STATIC" -eq 0 ]; then
  exit $FAILED
fi

# ------------------------------------------------------- 2. cross-module coupling
echo "=== Cross-module coupling ==="
COUPLED=0
for m in "${KITS[@]}"; do
  for other in "${KITS[@]}"; do
    [ "$m" = "$other" ] && continue
    # Strip comment lines before matching: every module documents in prose which
    # shipped modules it deliberately does NOT reference, and that is not coupling.
    hits=$(cat "$m"/*.cs 2>/dev/null \
            | sed -e 's://.*::' -e '/^[[:space:]]*\*/d' \
            | grep -c "\b$other\b")
    if [ "${hits:-0}" -gt 0 ]; then
      echo "  $m references $other in executable code ($hits)"
      COUPLED=1; FAILED=1
    fi
  done
done
[ "$COUPLED" -eq 0 ] && echo "  clean — no module references another in code"
echo

# ------------------------------------------- 3. single-assembly zero-dependency
echo "=== Single-assembly build (proves no host/addon references) ==="
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
mkdir -p "$WORK/src"

for m in "${KITS[@]}"; do
  # Per-module subdirectory: a flat copy silently overwrites the shared Log.cs
  # basenames (14 modules ship one) and yields CS0103 errors that look exactly
  # like coupling violations.
  mkdir -p "$WORK/src/$m"
  cp "$m"/*.cs "$WORK/src/$m/" 2>/dev/null
done

# BuildIdKit's BuildInfo.cs consumes GitBuildStamp, which its .targets generates
# at build time into obj/. A source copy cannot carry it, so synthesize the same
# shape here. Without this the check fails CS0103 on a module that is not coupled
# to anything — which is how this check silently stopped covering the library.
if [ -d "$WORK/src/BuildIdKit" ]; then
  cat > "$WORK/src/BuildIdKit/GitBuildStamp.stub.cs" <<'STUB'
// Stand-in for the BuildIdKit.targets-generated GitBuildStamp, which only exists
// after a real build. Present so this static check can cover BuildIdKit at all.
namespace BuildIdKit
{
    internal static class GitBuildStamp
    {
        internal const string Hash = "verify-stub";
        internal const string BuildTime = "verify-stub";
    }
}
STUB
fi

cat > "$WORK/zerodep.csproj" <<'PROJ'
<Project Sdk="Godot.NET.Sdk/4.6.0">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <NoWarn>$(NoWarn);CS0436</NoWarn>
  </PropertyGroup>
</Project>
PROJ

build_out=$( cd "$WORK" && dotnet build -t:Rebuild 2>&1 )
if printf '%s\n' "$build_out" | grep -q "Build succeeded"; then
  echo "  Build succeeded — no module reaches outside Godot/System"
  printf '%s\n' "$build_out" | grep -E "Warning\(s\)|Error\(s\)" | sed 's/^/  /'
else
  echo "  BUILD FAILED:"
  printf '%s\n' "$build_out" | grep -E "error |Error\(s\)" | head -20 | sed 's/^/  /'
  FAILED=1
fi
echo

if [ "$FAILED" -eq 0 ]; then
  echo "ALL CHECKS PASSED"
else
  echo "ONE OR MORE CHECKS FAILED"
fi
exit $FAILED
