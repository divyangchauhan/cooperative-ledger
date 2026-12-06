using System.IO.Compression;
using System.Xml.Linq;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class LedgerTests : IDisposable
{
    private const string AdminPassword = "test-admin-password";
    private const string StaffPassword = "test-staff-password";
    private readonly string folder = Path.Combine(Path.GetTempPath(), "CooperativeLedger.Tests", Guid.NewGuid().ToString("N"));
    private readonly LedgerApplication app;
    private readonly string database;
    private readonly Guid admin;
    public LedgerTests()
    {
        Directory.CreateDirectory(folder);
        database = Path.Combine(folder, "ledger.sqlite");
        app = NewApp(database);
        app.Setup("Synthetic Housing Society", "admin", AdminPassword);
        admin = app.SignIn("admin", AdminPassword);
    }
    private static LedgerApplication NewApp(string path) => new(new SqliteLedgerStore(path), new ExcelLedgerExporter());
    private Member Member(string id = "0012", string name = "Asha Shah") => app.SaveMember(admin, null, id, name, new(2020, 2, 29));
    private Guid Staff()
    {
        app.CreateStaff(admin, "operator", StaffPassword);
        return app.SignIn("operator", StaffPassword);
    }

    [Fact]
    public void Setup_is_once_only_and_sign_in_survives_restart()
    {
        Assert.Throws<LedgerException>(() => app.Setup("Other", "other", AdminPassword));
        var restarted = NewApp(database);
        var token = restarted.SignIn("ADMIN", AdminPassword);
        Assert.Equal(StaffRole.Administrator, restarted.CurrentAccount(token).Role);
        Assert.Equal("Synthetic Housing Society", restarted.SocietyName);
        Assert.Throws<LedgerException>(() => restarted.SignIn("admin", "incorrect"));
    }

    [Fact]
    public void Passwords_use_unique_salts_and_are_not_stored_in_plaintext()
    {
        app.CreateStaff(admin, "second", AdminPassword);
        using var db = new SqliteConnection($"Data Source={database};Pooling=False"); db.Open();
        using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT password_hash FROM staff";
        using var reader = cmd.ExecuteReader(); var hashes = new List<string>();
        while (reader.Read()) hashes.Add(reader.GetString(0));
        Assert.Equal(2, hashes.Distinct().Count());
        Assert.All(hashes, h => { Assert.StartsWith("pbkdf2-sha256$600000$", h); Assert.DoesNotContain(AdminPassword, h); });
    }

    [Fact]
    public void Member_identity_dates_and_leading_zeros_survive_edit_and_restart()
    {
        var initial = Member();
        var edited = app.SaveMember(admin, initial.Id, "00012", "Asha S. Shah", initial.JoiningDate, initial.Revision);
        var restarted = NewApp(database); var token = restarted.SignIn("admin", AdminPassword);
        var saved = Assert.Single(restarted.SearchMembers(token, "shah"));
        Assert.Equal(initial.Id, saved.Id); Assert.Equal("00012", saved.MemberId);
        Assert.Equal("Asha S. Shah", saved.FullName); Assert.Equal(new DateOnly(2020, 2, 29), saved.JoiningDate);
        Assert.Equal(2, edited.Revision); Assert.Single(restarted.SearchMembers(token, "00012"));
    }

    [Fact]
    public void Duplicate_ids_and_stale_edits_do_not_modify_members_or_audit()
    {
        var initial = Member("Ab001");
        Assert.Throws<LedgerException>(() => Member(" ab001 ", "Another person"));
        app.SaveMember(admin, initial.Id, initial.MemberId, "Corrected name", initial.JoiningDate, initial.Revision);
        Assert.Throws<LedgerException>(() => app.SaveMember(admin, initial.Id, initial.MemberId, "Stale name", initial.JoiningDate, initial.Revision));
        var snapshot = new SqliteLedgerStore(database).ReadExport(DateTimeOffset.UtcNow);
        Assert.Equal("Corrected name", Assert.Single(snapshot.Members).FullName);
        Assert.Equal(3, snapshot.History.Count); // setup, creation, successful edit
    }

    [Theory]
    [InlineData("", "Valid name")]
    [InlineData("123", " ")]
    [InlineData("12\n3", "Valid name")]
    public void Invalid_members_are_rejected(string id, string name)
    {
        Assert.Throws<LedgerException>(() => Member(id, name)); Assert.Empty(app.SearchMembers(admin));
    }

    [Fact]
    public void Staff_can_manage_members_and_export_but_cannot_manage_accounts_or_restore()
    {
        var staff = Staff();
        app.SaveMember(staff, null, "0007", "Staff entered member", new(2025, 1, 1));
        Assert.Single(app.SearchMembers(staff));
        var backup = Path.Combine(folder, "staff-backup.sqlite"); app.Backup(staff, backup);
        app.ExportExcel(staff, Path.Combine(folder, "staff-export.xlsx"));
        Assert.Throws<LedgerException>(() => app.GetStaff(staff));
        Assert.Throws<LedgerException>(() => app.CreateStaff(staff, "intruder", StaffPassword));
        Assert.Throws<LedgerException>(() => app.ResetStaffPassword(staff, app.CurrentAccount(staff).Id, "another-password"));
        Assert.Throws<LedgerException>(() => app.Restore(staff, backup));
    }

    [Fact]
    public void Resetting_staff_password_revokes_old_sessions_and_preserves_admin()
    {
        var staff = Staff(); var id = app.CurrentAccount(staff).Id;
        app.ResetStaffPassword(admin, id, "replacement-password");
        Assert.Throws<LedgerException>(() => app.SearchMembers(staff));
        Assert.Throws<LedgerException>(() => app.SignIn("operator", StaffPassword));
        Assert.Equal(id, app.CurrentAccount(app.SignIn("operator", "replacement-password")).Id);
        Assert.Throws<LedgerException>(() => app.ResetStaffPassword(admin, app.CurrentAccount(admin).Id, "replacement-password"));
        Assert.Equal(StaffRole.Administrator, app.CurrentAccount(admin).Role);
    }

    [Fact]
    public void Changing_password_requires_current_password_and_revokes_sessions()
    {
        Assert.Throws<LedgerException>(() => app.ChangePassword(admin, "wrong-password", "new-admin-password"));
        app.ChangePassword(admin, AdminPassword, "new-admin-password");
        Assert.Throws<LedgerException>(() => app.SearchMembers(admin));
        Assert.Throws<LedgerException>(() => app.SignIn("admin", AdminPassword));
        Assert.Equal(StaffRole.Administrator, app.CurrentAccount(app.SignIn("admin", "new-admin-password")).Role);
    }

    [Fact]
    public void Unauthenticated_and_signed_out_operations_are_rejected()
    {
        Assert.Throws<LedgerException>(() => app.SearchMembers(Guid.NewGuid()));
        app.SignOut(admin);
        Assert.Throws<LedgerException>(() => Member());
        Assert.Throws<LedgerException>(() => app.Backup(admin, Path.Combine(folder, "no.sqlite")));
    }

    [Fact]
    public void Backup_restores_exact_records_accounts_and_audit_and_keeps_previous_database()
    {
        var original = Member(); var staff = Staff();
        var backup = Path.Combine(folder, "snapshot.sqlite"); app.Backup(admin, backup);
        Assert.Equal(backup, app.LastBackup(admin)!.Path);
        Member("0020", "Later member");
        var restored = app.Restore(admin, backup);
        Assert.Throws<LedgerException>(() => app.SearchMembers(admin));
        Assert.Throws<LedgerException>(() => app.SearchMembers(staff));
        var token = app.SignIn("operator", StaffPassword);
        Assert.Equal(original, Assert.Single(app.SearchMembers(token)));
        var previous = NewApp(restored.PreviousDatabasePath);
        Assert.Equal(2, previous.SearchMembers(previous.SignIn("admin", AdminPassword)).Count);
        Assert.Equal(3, new SqliteLedgerStore(database).ReadExport(DateTimeOffset.UtcNow).History.Count);
    }

    [Fact]
    public void Backup_can_restore_on_a_replacement_computer()
    {
        Member(); var backup = Path.Combine(folder, "portable.sqlite"); app.Backup(admin, backup);
        var replacement = NewApp(Path.Combine(folder, "replacement", "ledger.sqlite"));
        replacement.Setup("Temporary recovery society", "recovery", "temporary-password");
        replacement.Restore(replacement.SignIn("recovery", "temporary-password"), backup);
        Assert.Throws<LedgerException>(() => replacement.SignIn("recovery", "temporary-password"));
        Assert.Single(replacement.SearchMembers(replacement.SignIn("admin", AdminPassword)));
        Assert.Equal("Synthetic Housing Society", replacement.SocietyName);
    }

    [Theory]
    [InlineData("corrupt")]
    [InlineData("foreign")]
    [InlineData("future")]
    [InlineData("uninitialized")]
    public void Invalid_backup_does_not_change_live_database(string kind)
    {
        Member(); var path = Path.Combine(folder, "bad.sqlite");
        if (kind == "corrupt") File.WriteAllText(path, "not a sqlite database");
        else if (kind == "uninitialized") _ = new SqliteLedgerStore(path);
        else
        {
            app.Backup(admin, path);
            using var db = new SqliteConnection($"Data Source={path};Pooling=False"); db.Open();
            using var command = db.CreateCommand(); command.CommandText = kind == "foreign" ? "PRAGMA application_id=123" : "PRAGMA user_version=999"; command.ExecuteNonQuery();
        }
        var before = File.ReadAllBytes(database);
        Assert.Throws<LedgerException>(() => app.Restore(admin, path));
        Assert.Equal(before, File.ReadAllBytes(database)); Assert.Single(app.SearchMembers(admin));
    }

    [Fact]
    public void Backup_and_export_never_overwrite_existing_files_or_the_live_database()
    {
        Member(); var backup = Path.Combine(folder, "existing.sqlite"); app.Backup(admin, backup);
        var before = File.ReadAllBytes(backup);
        Assert.Throws<LedgerException>(() => app.Backup(admin, backup));
        Assert.Throws<LedgerException>(() => app.ExportExcel(admin, backup));
        Assert.Throws<LedgerException>(() => app.Backup(admin, database));
        Assert.Throws<LedgerException>(() => app.Restore(admin, database));
        Assert.Equal(before, File.ReadAllBytes(backup));
    }

    [Fact]
    public void Failed_destination_leaves_records_and_backup_status_unchanged()
    {
        Member();
        Assert.Throws<LedgerException>(() => app.Backup(admin, Path.Combine(folder, "absent", "backup.sqlite")));
        Assert.Null(app.LastBackup(admin)); Assert.Single(app.SearchMembers(admin));
    }

    [Fact]
    public void Excel_export_preserves_text_identifiers_history_and_excludes_credentials()
    {
        var member = Member("000012", "=SUM(1,2)");
        app.SaveMember(admin, member.Id, member.MemberId, "Asha Shah", member.JoiningDate, member.Revision);
        Staff();
        var export = Path.Combine(folder, "all.xlsx"); app.ExportExcel(admin, export);
        using var zip = ZipFile.OpenRead(export);
        var sheets = zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal) && e.FullName.EndsWith(".xml", StringComparison.Ordinal)).ToArray();
        Assert.Equal(15, sheets.Length);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var xml = string.Join("\n", zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.Ordinal)).Select(e => { using var r = new StreamReader(e.Open()); return r.ReadToEnd(); }));
        Assert.Contains("000012", xml); Assert.Contains("2020-02-29", xml); Assert.Contains("Asha Shah", xml);
        Assert.Contains("=SUM(1,2)", xml); Assert.DoesNotContain("pbkdf2", xml); Assert.DoesNotContain(AdminPassword, xml); Assert.DoesNotContain(StaffPassword, xml);
        foreach (var entry in sheets) { using var stream = entry.Open(); Assert.Empty(XDocument.Load(stream).Descendants(ns + "f")); }
        using var memberSheet = zip.GetEntry("xl/worksheets/sheet2.xml")!.Open();
        var cell = XDocument.Load(memberSheet).Descendants(ns + "c").Single(c => c.Attribute("r")?.Value == "B2");
        Assert.Contains(cell.Attribute("t")!.Value, new[] { "s", "inlineStr" });
        Assert.Equal(4, new SqliteLedgerStore(database).ReadExport(DateTimeOffset.UtcNow).History.Count);
    }

    [Fact]
    public void Excel_splits_large_tables_without_losing_rows_or_repeated_headers()
    {
        var members = Enumerable.Range(1, 5).Select(i => new Member(Guid.NewGuid(), $"{i:D4}", $"Person {i}", new(2025, 1, 1), 1)).ToArray();
        var file = Path.Combine(folder, "split.xlsx");
        new ExcelLedgerExporter(maximumDataRowsPerSheet: 2).Export(new("Test society", DateTimeOffset.UtcNow, members, [], []), file);
        using var workbook = new ClosedXML.Excel.XLWorkbook(file);
        var sheets = workbook.Worksheets.Where(s => s.Name == "Members" || s.Name.StartsWith("Members ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(3, sheets.Length);
        Assert.Equal(new[] { "0001", "0002", "0003", "0004", "0005" }, sheets.SelectMany(s => s.RowsUsed().Skip(1).Select(r => r.Cell(2).GetString())));
        Assert.All(sheets, s => Assert.Equal("Member ID", s.Cell(1, 2).GetString()));
    }

    [Fact]
    public void Recovery_from_corrupt_live_database_preserves_damaged_file_and_restores_backup()
    {
        Member(); var backup = Path.Combine(folder, "good.sqlite"); app.Backup(admin, backup);
        File.WriteAllText(database, "damaged live file");
        Assert.Throws<LedgerException>(() => NewApp(database));
        var receipt = SqliteLedgerStore.RecoverUnavailableDatabase(database, backup);
        Assert.Equal("damaged live file", File.ReadAllText(receipt.PreviousDatabasePath));
        var recovered = NewApp(database);
        Assert.Single(recovered.SearchMembers(recovered.SignIn("admin", AdminPassword)));
    }

    [Fact]
    public void Invalid_history_in_backup_is_rejected_before_replacement()
    {
        Member(); var backup = Path.Combine(folder, "bad-history.sqlite"); app.Backup(admin, backup);
        using (var db = new SqliteConnection($"Data Source={backup};Pooling=False"))
        {
            db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "UPDATE history SET recorded_at='bad-date'"; cmd.ExecuteNonQuery();
        }
        var before = File.ReadAllBytes(database);
        Assert.Throws<LedgerException>(() => app.Restore(admin, backup));
        Assert.Equal(before, File.ReadAllBytes(database));
    }

    public void Dispose() { Directory.Delete(folder, recursive: true); }
}
