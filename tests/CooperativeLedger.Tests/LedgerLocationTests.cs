using System.Security.Cryptography;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Tests;

public sealed class LedgerLocationTests : IDisposable
{
    // Keep chosen folders outside AppData, just like the shipped selector.
    private readonly string root = Path.GetFullPath(Path.Combine("artifacts", "location-tests", Guid.NewGuid().ToString("N")));
    private const string Password = "Synthetic-location-42";
    private string Profile => Path.Combine(root, "profile");
    private string Previous => Path.Combine(root, "previous");
    private LedgerLocation Locations => new(Profile, Previous, [Path.Combine(root, "blocked")]);

    [Fact]
    public void Remembered_location_reopens_same_records_and_credentials()
    {
        var path = Path.Combine(root, "chosen");
        using (var folder = Locations.Create(path))
        {
            var app = new LedgerApplication(new SqliteLedgerStore(folder.DatabasePath), new ExcelLedgerExporter());
            app.Setup("Chosen society", "admin", Password);
            app.SaveMember(app.SignIn("admin", Password), null, "0007", "Synthetic Member", new(2026, 1, 1));
            Locations.Remember(folder);
        }
        using var reopened = Locations.Open(Locations.ReadRememberedDirectory()!);
        var again = new LedgerApplication(SqliteLedgerStore.OpenExisting(reopened.DatabasePath), new ExcelLedgerExporter());
        Assert.Equal("0007", Assert.Single(again.SearchMembers(again.SignIn("admin", Password), "")).MemberId);
        Assert.Equal("Chosen society", again.SocietyName);
    }

    [Fact]
    public void Missing_remembered_folder_never_creates_a_replacement()
    {
        var path = Path.Combine(root, "chosen");
        using (var folder = Locations.Create(path)) { _ = new SqliteLedgerStore(folder.DatabasePath); Locations.Remember(folder); }
        Directory.Move(path, path + "-moved");
        Assert.Throws<LedgerException>(() => Locations.Open(Locations.ReadRememberedDirectory()!));
        Assert.False(Directory.Exists(path));
        using var found = Locations.Open(path + "-moved");
        Locations.Remember(found);
        Assert.Equal(path + "-moved", Locations.ReadRememberedDirectory());
    }

    [Fact]
    public void Missing_database_and_invalid_preferences_do_not_create_a_ledger()
    {
        Directory.CreateDirectory(Profile);
        File.WriteAllText(Path.Combine(Profile, "ledger-location.json"), "invalid json");
        Assert.Throws<LedgerException>(() => Locations.ReadRememberedDirectory());
        Assert.Throws<LedgerException>(() => Locations.Open(Profile));
        Assert.Throws<LedgerException>(() => SqliteLedgerStore.OpenExisting(Path.Combine(Profile, "ledger.sqlite")));
        Assert.False(File.Exists(Path.Combine(Profile, "ledger.sqlite")));
    }

    [Fact]
    public void Creation_preserves_existing_files_and_folder_lease_is_exclusive()
    {
        var path = Path.Combine(root, "chosen");
        using (var folder = Locations.Create(path))
        {
            _ = new SqliteLedgerStore(folder.DatabasePath);
            Assert.Throws<LedgerException>(() => Locations.Open(path));
            Assert.Throws<LedgerException>(() => Locations.Create(path));
        }
        var bytes = File.ReadAllBytes(Path.Combine(path, "ledger.sqlite"));
        Assert.Throws<LedgerException>(() => Locations.Create(path));
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(path, "ledger.sqlite")));
        using var reopened = Locations.Open(path);
    }

    [Fact]
    public void Migration_copies_committed_wal_data_without_changing_source()
    {
        Directory.CreateDirectory(Previous);
        var source = Path.Combine(Previous, "ledger.sqlite");
        var app = new LedgerApplication(new SqliteLedgerStore(source), new ExcelLedgerExporter());
        app.Setup("Previous society", "admin", Password);
        using var keeper = new SqliteConnection($"Data Source={source};Pooling=False");
        keeper.Open();
        app.SaveMember(app.SignIn("admin", Password), null, "0009", "WAL Member", new(2026, 1, 1));
        using (var command = keeper.CreateCommand()) { command.CommandText = "PRAGMA journal_mode=WAL"; Assert.Equal("wal", command.ExecuteScalar()); }
        using (var command = keeper.CreateCommand()) { command.CommandText = "PRAGMA wal_autocheckpoint=0; UPDATE members SET full_name='Committed WAL Member' WHERE member_id='0009';"; command.ExecuteNonQuery(); }
        Assert.True(File.Exists(source + "-wal"));
        var before = SharedHash(source);
        using var copied = Locations.CopyPrevious(Path.Combine(root, "copy"));
        var migrated = new LedgerApplication(SqliteLedgerStore.OpenExisting(copied.DatabasePath), new ExcelLedgerExporter());
        Assert.Equal("Previous society", migrated.SocietyName);
        Assert.Equal("0009", Assert.Single(migrated.SearchMembers(migrated.SignIn("admin", Password), "")).MemberId);
        Assert.Equal("Committed WAL Member", Assert.Single(migrated.SearchMembers(migrated.SignIn("admin", Password), "")).FullName);
        Assert.Equal(before, SharedHash(source));
        Assert.Equal("0009", Assert.Single(app.SearchMembers(app.SignIn("admin", Password), "")).MemberId);
    }

    [Fact]
    public void Failed_migration_preserves_original_and_does_not_remember_destination()
    {
        Directory.CreateDirectory(Previous);
        File.WriteAllText(Path.Combine(Previous, "ledger.sqlite"), "not a database");
        Assert.ThrowsAny<Exception>(() => Locations.CopyPrevious(Path.Combine(root, "copy")));
        Assert.Equal("not a database", File.ReadAllText(Path.Combine(Previous, "ledger.sqlite")));
        Assert.False(File.Exists(Path.Combine(root, "copy", "ledger.sqlite")));
        Assert.Empty(Directory.GetFiles(Path.Combine(root, "copy"), "*.tmp"));
        Assert.Null(Locations.ReadRememberedDirectory());
        using var retry = Locations.Create(Path.Combine(root, "copy"));
    }

    [Fact]
    public void Migration_refuses_an_active_source_or_nonempty_destination()
    {
        Directory.CreateDirectory(Previous);
        _ = new SqliteLedgerStore(Path.Combine(Previous, "ledger.sqlite"));
        using (var source = Locations.Open(Previous))
            Assert.Throws<LedgerException>(() => Locations.CopyPrevious(Path.Combine(root, "copy")));
        Directory.CreateDirectory(Path.Combine(root, "copy"));
        File.WriteAllText(Path.Combine(root, "copy", "keep.txt"), "keep");
        Assert.Throws<LedgerException>(() => Locations.CopyPrevious(Path.Combine(root, "copy")));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(root, "copy", "keep.txt")));
    }

    [Theory]
    [InlineData("blocked")]
    [InlineData("blocked/nested")]
    [InlineData("blocked/../blocked/nested")]
    public void Forbidden_location_is_rejected_before_writing(string suffix)
    {
        var path = Path.Combine(root, suffix);
        Assert.Throws<LedgerException>(() => Locations.Create(path));
        Assert.False(Directory.Exists(path));
    }

    [Fact]
    public void Production_policy_rejects_appdata_network_and_installation_paths()
    {
        var manager = LedgerLocation.ForCurrentUser(Profile);
        Assert.Throws<LedgerException>(() => manager.ValidateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CooperativeLedger")));
        Assert.Throws<LedgerException>(() => manager.ValidateDirectory(AppContext.BaseDirectory));
        Assert.Throws<LedgerException>(() => manager.ValidateDirectory(@"\\server\share\ledger"));
        Assert.Throws<LedgerException>(() => manager.ValidateDirectory("relative-folder"));
    }

    private static byte[] SharedHash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return SHA256.HashData(stream);
    }

    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
}
