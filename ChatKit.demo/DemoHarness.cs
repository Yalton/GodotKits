using Godot;
using System.Linq;
using ChatKit;

/// <summary>Minimal IChatContext double for exercising the seam headless, with no real host.</summary>
public sealed class TestChatContext : IChatContext
{
    public bool ChatAllowed { get; set; } = true;
    public bool GameplaySuppressed { get; private set; }

    public bool IsKnownPeer(long peerId) => true;
    public string DisplayNameFor(long peerId) => $"Tester{peerId}";
    public void SetGameplaySuppressed(bool suppressed) => GameplaySuppressed = suppressed;
}

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        // --- ChatPolicy: pure, verified against the real implementation (not the catalog's guess) ---

        Check("MaxLength is 256", ChatPolicy.MaxLength == 256);

        Check("Sanitize trims surrounding whitespace",
            ChatPolicy.Sanitize("  hello  ") == "hello");

        Check("Sanitize collapses newlines",
            !ChatPolicy.Sanitize("a\nb\r\nc").Contains('\n'));

        // Folded in from ChatPolicyTests.SanitizesWhitespaceAndLineBreaks: trim and CRLF-collapse
        // combine without also collapsing the surrounding spaces down to one -- a distinct guarantee
        // from "no \n present" above (that assertion alone wouldn't catch a Sanitize that collapsed
        // runs of whitespace to a single space).
        Check("Sanitize combines trim and CRLF-collapse without also squashing surrounding spaces",
            ChatPolicy.Sanitize("  hello \r\n world  ") == "hello   world");

        string tooLong = new string('x', ChatPolicy.MaxLength + 50);
        Check("Sanitize truncates to MaxLength",
            ChatPolicy.Sanitize(tooLong).Length <= ChatPolicy.MaxLength);

        Check("Sanitize handles an empty string without throwing",
            ChatPolicy.Sanitize("") == "");

        // Folded in from ChatPolicyTests.EmptyInputRemainsEmpty: a distinct case from "" above --
        // this exercises Trim() actually consuming a whitespace-only input down to nothing.
        Check("Sanitize reduces a whitespace-only string to empty",
            ChatPolicy.Sanitize(" \r\n ") == "");

        Check("EscapeBbCode neutralises a bbcode open bracket",
            ChatPolicy.EscapeBbCode("[b]bold[/b]") != "[b]bold[/b]");

        Check("EscapeBbCode leaves plain text alone",
            ChatPolicy.EscapeBbCode("plain text") == "plain text");

        // Folded in from ChatPolicyTests.EscapesBbCodeDelimiters: a distinct case from the two above
        // -- verifies the *exact* multi-bracket escape output (open/close, two pairs), not just that
        // brackets get touched somehow.
        Check("EscapeBbCode escapes every bracket in a multi-tag string exactly",
            ChatPolicy.EscapeBbCode("[color=red]name[/color]") == "[lb]color=red[rb]name[lb]/color[rb]");

        // --- TextChatManager: autoload wiring, and inert-without-context safety ---

        var m = TextChatManager.Instance;
        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            Check("IsTyping is false when nothing is focused", !TextChatManager.IsTyping);

            bool submitThrew = false;
            try { m.SubmitText("hello from the smoke test"); }
            catch (System.Exception e) { submitThrew = true; GD.Print($"  threw: {e.Message}"); }
            Check("SubmitText with no context attached does not throw", !submitThrew);

            // --- Offline-peer trap coverage ---
            //
            // Godot 4.6 auto-attaches an OfflineMultiplayerPeer to every SceneTree, so
            // Multiplayer.HasMultiplayerPeer()/IsServer() both report true even with no real peer.
            // This module relays chat over RPC, so TextChatManager.Relay() and RequestMessage() both
            // guard on a genuine, non-offline peer (see TextChatManager.cs) rather than trusting
            // IsServer(). What's directly observable headless: with a context attached but still no
            // real multiplayer peer, a locally-submitted message is still delivered locally (proving
            // the "no real peer" branch takes the safe local-accept path instead of silently doing
            // nothing, or worse, treating itself as an authoritative server for a session that
            // doesn't exist) and the call still doesn't throw (proving the Rpc() broadcast this path
            // skips -- see AcceptMessage's `if (HasRealPeer())` guard -- isn't reached/attempted).
            // Outward communication is by signal so GDScript and the editor's
            // connect panel can reach it. Every parameter is a primitive, so the
            // generated C# event keeps the original signature and subscribing
            // below is unchanged.
            Check("MessageReceived is a Godot signal",
                m.HasSignal(TextChatManager.SignalName.MessageReceived));

            var context = new TestChatContext();
            m.AttachContext(context);
            long receivedPeer = -1;
            string receivedText = "";
            void OnMessage(long peerId, string name, string text) { receivedPeer = peerId; receivedText = text; }
            m.MessageReceived += OnMessage;
            bool offlineSubmitThrew = false;
            try { m.SubmitText("hello while offline"); }
            catch (System.Exception e) { offlineSubmitThrew = true; GD.Print($"  threw: {e.Message}"); }
            m.MessageReceived -= OnMessage;
            Check("SubmitText with a context attached but no real multiplayer peer does not throw",
                !offlineSubmitThrew);
            Check("...and still delivers the message locally (safe local-accept, not a dropped relay attempt)",
                receivedPeer != -1 && receivedText == "hello while offline");

            // --- Close() covers the fifth original coupling site (SessionManager.Instance.MatchEnded
            // += CloseInput), which a host now calls itself on match end. Simulate having opened chat
            // (which would have suppressed gameplay input) by setting the context's flag directly --
            // _UnhandledInput can't be driven headless -- then verify Close() actually lifts it rather
            // than trusting that it does. This is genuinely falsifiable: if Close() didn't call
            // SetGameplaySuppressed(false), or called it before the flag was set, this stays true.
            context.SetGameplaySuppressed(true);
            m.Close();
            Check("Close() lifts gameplay-input suppression via the attached context",
                !context.GameplaySuppressed);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
