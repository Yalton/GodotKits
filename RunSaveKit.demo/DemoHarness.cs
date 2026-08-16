#nullable enable
using Godot;
using Godot.Collections;
using System.Linq;
using System.Text;
using RunSaveKit;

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

    // A key for the demo only. A shipped game must supply one from somewhere a
    // repository is not — see the module README.
    private static byte[] DemoKey => Encoding.UTF8.GetBytes(new string('d', 32));
    private static byte[] OtherKey => Encoding.UTF8.GetBytes(new string('x', 32));

    private static string Path(string name) => $"user://demo_{name}.dat";

    private static Dictionary Payload(int wave = 3) => new()
    {
        ["wave"] = wave,
        ["health"] = 72.5f,
        ["items"] = new Array { "sword", "torch" },
    };

    public override void _Ready()
    {
        // ------------------------------------------------------------- round trip
        var plain = new SaveSlot(Path("plain"), version: 1);
        plain.Delete();
        Check("a slot with no file reports it does not exist", !plain.Exists());

        var missing = plain.TryLoad(out var nothing);
        Check("loading a missing save is Missing, not an error — a first run looks like this",
            missing.Outcome == LoadOutcome.Missing && nothing is null && !missing.Success);
        Check("...and nothing was discarded", !missing.Discarded);

        Check("saving reports success", plain.Save(Payload()));
        Check("...and the file now exists", plain.Exists());

        var loaded = plain.TryLoad(out var payload);
        Check("a saved payload loads back", loaded.Outcome == LoadOutcome.Loaded && loaded.Success);
        Check("...with its values intact",
            payload is not null && (int)payload["wave"] == 3
            && Mathf.IsEqualApprox((float)payload["health"], 72.5f)
            && payload["items"].AsGodotArray().Count == 2);
        Check("...and reports the version it was written with", loaded.Version == 1);
        Check("the version stamp is present under the reserved key",
            payload is not null && payload.ContainsKey(SaveSlot.VersionKey));

        Check("deleting removes the file", plain.Delete() && !plain.Exists());
        Check("deleting again reports nothing was there", !plain.Delete());

        // -------------------------------------------------------------- encryption
        var secure = new SaveSlot(Path("secure"), version: 1, encryptionKey: DemoKey);
        secure.Delete();
        Check("an encrypted save writes", secure.Save(Payload(9)));

        var reread = secure.TryLoad(out var securePayload);
        Check("...and reads back with the same key",
            reread.Outcome == LoadOutcome.Loaded && securePayload is not null
            && (int)securePayload["wave"] == 9);

        var wrongKey = new SaveSlot(Path("secure"), version: 1, encryptionKey: OtherKey);
        var refused = wrongKey.TryLoad(out var none, discardOnFailure: false);
        Check("the wrong key reports Unreadable rather than throwing",
            refused.Outcome == LoadOutcome.Unreadable && none is null);
        Check("...and with discard off, the file survives", secure.Exists());

        var wrongKeyWiping = new SaveSlot(Path("secure"), version: 1, encryptionKey: OtherKey);
        var wiped = wrongKeyWiping.TryLoad(out _);
        Check("with discard on, an unreadable save is deleted and says so",
            wiped.Outcome == LoadOutcome.Unreadable && wiped.Discarded && !secure.Exists());

        // --------------------------------------------------------------- corruption
        var corrupt = new SaveSlot(Path("corrupt"), version: 1);
        corrupt.Delete();
        using (var raw = FileAccess.Open(Path("corrupt"), FileAccess.ModeFlags.Write))
            raw.StoreString("this is not json at all");

        var broken = corrupt.TryLoad(out var brokenPayload);
        Check("a file that is not a save reports Corrupt",
            broken.Outcome == LoadOutcome.Corrupt && brokenPayload is null);
        Check("...and is discarded so Continue does not fail forever",
            broken.Discarded && !corrupt.Exists());

        corrupt.Delete();
        using (var raw = FileAccess.Open(Path("corrupt"), FileAccess.ModeFlags.Write))
            raw.StoreString("[1, 2, 3]");
        Check("valid JSON that is not a dictionary is also Corrupt",
            corrupt.TryLoad(out _).Outcome == LoadOutcome.Corrupt);

        // ----------------------------------------------------------------- versions
        var v1 = new SaveSlot(Path("versioned"), version: 1);
        v1.Delete();
        v1.Save(Payload(4));

        var v2NoMigrator = new SaveSlot(Path("versioned"), version: 2);
        var tooOld = v2NoMigrator.TryLoad(out _, discardOnFailure: false);
        Check("an older save with no migrator is VersionTooOld",
            tooOld.Outcome == LoadOutcome.VersionTooOld && tooOld.Version == 1);
        Check("...and reports the version it found", !tooOld.Success);

        var v2 = new SaveSlot(Path("versioned"), version: 2, migrate: (from, data) =>
        {
            data["migrated_from"] = from;
            return data;
        });
        var migrated = v2.TryLoad(out var migratedPayload);
        Check("a migrator upgrades an older save",
            migrated.Outcome == LoadOutcome.Migrated && migrated.Success);
        Check("...receiving the version it came from",
            migratedPayload is not null && (int)migratedPayload["migrated_from"] == 1);
        Check("...and the migrated save is not discarded", !migrated.Discarded && v2.Exists());

        var rejecting = new SaveSlot(Path("versioned"), version: 2, migrate: (_, _) => null);
        var rejected = rejecting.TryLoad(out _, discardOnFailure: false);
        Check("a migrator returning null rejects the save",
            rejected.Outcome == LoadOutcome.VersionTooOld);

        v1.Delete();
        var future = new SaveSlot(Path("versioned"), version: 5);
        future.Save(Payload(1));
        var older = new SaveSlot(Path("versioned"), version: 2);
        var tooNew = older.TryLoad(out _);
        Check("a newer save reports VersionTooNew", tooNew.Outcome == LoadOutcome.VersionTooNew);
        Check("...and is NEVER discarded, even with discard on — the player may have launched an old build",
            !tooNew.Discarded && future.Exists());
        future.Delete();

        // ------------------------------------------------------------- atomic write
        var atomic = new SaveSlot(Path("atomic"), version: 1);
        atomic.Delete();
        atomic.Save(Payload(1));
        atomic.Save(Payload(2));
        var overwritten = atomic.TryLoad(out var latest);
        Check("saving over an existing file replaces it",
            overwritten.Success && latest is not null && (int)latest["wave"] == 2);
        Check("no temporary file is left behind after a successful save",
            !FileAccess.FileExists(Path("atomic") + ".tmp"));
        atomic.Delete();

        // ------------------------------------------------------------------ guards
        Check("an empty path is rejected at construction",
            Throws<System.ArgumentException>(() => new SaveSlot("", 1)));
        Check("a null payload is rejected",
            Throws<System.ArgumentNullException>(() => new SaveSlot(Path("x"), 1).Save(null!)));
        Check("the slot reports its own path", new SaveSlot("user://p.dat", 1).Path == "user://p.dat");

        // clean up anything this run created
        foreach (var name in new[] { "plain", "secure", "corrupt", "versioned", "atomic" })
            new SaveSlot(Path(name), 1).Delete();

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }

    private static bool Throws<T>(System.Action action) where T : System.Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }
}
