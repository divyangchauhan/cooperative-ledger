using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Automation;
using CooperativeLedger.Application;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private const string LocationTitle = "Choose ledger location";

    private static void LocationChoice(string choice, string path)
    {
        ((SelectionItemPattern)Named(Window(LocationTitle), choice, ControlType.RadioButton).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        ((ValuePattern)Find(Window(LocationTitle), new PropertyCondition(AutomationElement.AutomationIdProperty, "LedgerFolderInput")).GetCurrentPattern(ValuePattern.Pattern)).SetValue(path);
    }

    private static void LocationError(string text) => Wait(() => Find(Window(LocationTitle),
        new PropertyCondition(AutomationElement.AutomationIdProperty, "LocationError")).Current.Name.Contains(text, StringComparison.OrdinalIgnoreCase), text);

    private static void LocationJourney()
    {
        var profile = Path.Combine(folder, "profile");
        var chosen = Path.Combine(folder, "data");
        var reopen = Environment.GetEnvironmentVariable("LEDGER_REOPEN_FOLDER");
        if (!string.IsNullOrEmpty(reopen))
        {
            Launch("--profile-dir", profile);
            LocationChoice("Open an existing ledger", reopen); Click("Continue", LocationTitle);
            SignIn("admin", AdminPassword);
            SelectRow("MembersGrid", "0033");
            Pass("Reinstalled package opens retained ledger with original credentials and member");
            Capture("retained-ledger"); CloseApp(); return;
        }

        Launch("--profile-dir", profile);
        Check(!Named(Window(LocationTitle), "Continue", ControlType.Button).Current.IsEnabled, "First launch requires an explicit storage action");
        CaptureStore("location-first-launch", LocationTitle); Click("Cancel", LocationTitle);
        Check(process.WaitForExit(10000) && !Directory.Exists(profile), "Cancel first launch writes no settings or ledger");

        Launch("--profile-dir", profile);
        LocationChoice("Create a ledger", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CooperativeLedger"));
        Click("Continue", LocationTitle); LocationError("outside AppData"); Pass("AppData is refused before ledger creation");
        Directory.CreateDirectory(chosen); File.WriteAllText(Path.Combine(chosen, "keep.txt"), "preserve");
        LocationChoice("Create a ledger", chosen); Click("Continue", LocationTitle); LocationError("empty folder");
        Check(File.ReadAllText(Path.Combine(chosen, "keep.txt")) == "preserve", "Nonempty folder is preserved");
        File.Delete(Path.Combine(chosen, "keep.txt"));
        Click("Browse folders", LocationTitle);
        Window("Choose ledger folder"); Capture("native-folder-picker"); Click("Cancel", "Choose ledger folder");
        Pass("Native folder picker opens and cancels");
        Click("Continue", LocationTitle);
        Fill("SocietyInput", "Location Test Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
        Click("Create administrator"); Status("Society created");
        Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Synthetic Location Member");
        Fill("JoiningDateInput", "1 January 2026"); Click("Save member"); Status("Member saved");
        Check(Query("SELECT member_id FROM members") == "0012", "New ledger uses chosen folder");
        Check(Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Choose another ledger")) == null, "Ledger switching is hidden while signed in");
        CloseApp(); Launch("--profile-dir", profile); SignIn("admin", AdminPassword);
        SelectRow("MembersGrid", "0012"); Pass("Restart remembers the folder and existing credentials"); CloseApp();

        var moved = chosen + "-moved";
        Directory.Move(chosen, moved);
        Launch("--profile-dir", profile); Window(LocationTitle);
        Check(!Directory.Exists(chosen), "Missing remembered folder is not recreated");
        Capture("missing-ledger-folder");
        LocationChoice("Open an existing ledger", moved); Click("Continue", LocationTitle);
        SignIn("admin", AdminPassword); SelectRow("MembersGrid", "0012"); Pass("Moved ledger can be located without losing records");
        Click("Sign out"); Click("Choose another ledger"); Click("Cancel", LocationTitle);
        SignIn("admin", AdminPassword); SelectRow("MembersGrid", "0012"); Pass("Cancelling ledger switch keeps the current ledger");
        Click("Sign out"); Click("Choose another ledger");
        LocationChoice("Create a ledger", Path.Combine(folder, "second-ledger")); Click("Continue", LocationTitle);
        Check(Id("SocietyInput").Current.IsEnabled, "Signed-out switching opens a different ledger"); CloseApp();

        // Seed an unpackaged AppData source to exercise packaged read-through.
        var migrationProfile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CooperativeLedger-location-tests", Guid.NewGuid().ToString("N"));
        var previous = Path.Combine(migrationProfile, "previous-ledger");
        var source = Path.Combine(previous, "ledger.sqlite");
        var app = new LedgerApplication(new SqliteLedgerStore(source), new ExcelLedgerExporter());
        app.Setup("Migration Test Society", "admin", AdminPassword);
        app.SaveMember(app.SignIn("admin", AdminPassword), null, "0033", "Synthetic Migrated Member", new(2026, 1, 1));
        var before = File.ReadAllBytes(source);
        var migrated = Path.Combine(folder, "migrated-ledger");
        Launch("--profile-dir", migrationProfile);
        LocationChoice("Copy previous ledger", migrated); CaptureStore("copy-previous-ledger", LocationTitle);
        using (var busySource = new FileStream(Path.Combine(previous, "ledger.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            Click("Continue", LocationTitle); LocationError("in use");
            Check(!File.Exists(Path.Combine(migrated, "ledger.sqlite")), "Packaged migration refuses an unpackaged source held by another process");
        }
        Click("Continue", LocationTitle);
        SignIn("admin", AdminPassword); SelectRow("MembersGrid", "0033");
        Check(before.SequenceEqual(File.ReadAllBytes(source)), "Copy preserves original database bytes and migrated credentials");
        Capture("migrated-ledger"); CloseApp();
        File.WriteAllText(Path.Combine(folder, "location-evidence.json"), JsonSerializer.Serialize(new { Profile = migrationProfile, Ledger = migrated, Source = previous }));
        Console.WriteLine($"PASS: {passed} ledger-location Windows UI checks.");
    }
}
