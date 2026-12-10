using System.Globalization;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Infrastructure;

public sealed partial class SqliteLedgerStore : ILedgerStore
{
    public const int SchemaVersion = 5;
    private const int ApplicationId = 0x434C4447;
    private readonly string databasePath;

    public SqliteLedgerStore(string databasePath) : this(databasePath, initialize: true) { }

    public static SqliteLedgerStore OpenExisting(string databasePath) => new(databasePath, initialize: true, requireExisting: true);

    private SqliteLedgerStore(string databasePath, bool initialize, bool requireExisting = false)
    {
        this.databasePath = Path.GetFullPath(databasePath);
        if (!requireExisting) Directory.CreateDirectory(Path.GetDirectoryName(this.databasePath)!);
        if (!initialize) return;
        var existed = File.Exists(this.databasePath);
        if (!existed && requireExisting) throw new LedgerException("The ledger file was not found. Locate the existing ledger instead of creating a replacement.");
        if (!existed) CreateDatabase();
        using var db = Open();
        Validate(db, requireSetup: false, allowLegacy: true);
        var version = Convert.ToInt64(Scalar(db, "PRAGMA user_version"));
        if (version < SchemaVersion)
        {
            if (existed)
            {
                var folder = Path.Combine(Path.GetDirectoryName(this.databasePath)!, "BeforeUpgrade");
                Directory.CreateDirectory(folder);
                using var copy = OpenFile(Path.Combine(folder, $"schema-{version}-{Guid.NewGuid():N}.sqlite"), SqliteOpenMode.ReadWriteCreate);
                db.BackupDatabase(copy);
            }
            UpgradeToCurrent(db);
        }
        Validate(db, requireSetup: false);
    }

    // Disaster recovery when the live database cannot be opened. The caller must have
    // exclusive ownership of this data folder, just as for normal restore.
    public static RestoreReceipt RecoverUnavailableDatabase(string databasePath, string backupPath)
        => new SqliteLedgerStore(databasePath, initialize: false).Restore(backupPath);

    // The caller holds both folder leases. Read the source without upgrading it,
    // and use SQLite backup so committed WAL pages are included in the copy.
    internal static void CopyForMigration(string source, string destination)
    {
        var staged = destination + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var db = OpenFile(source, SqliteOpenMode.ReadOnly))
            using (var target = OpenFile(staged, SqliteOpenMode.ReadWriteCreate))
            {
                Validate(db, requireSetup: false, allowLegacy: true);
                db.BackupDatabase(target);
                Validate(target, requireSetup: false, allowLegacy: true);
            }
            File.Move(staged, destination, overwrite: false);
        }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }

    private SqliteConnection Open() => OpenFile(databasePath, SqliteOpenMode.ReadWrite);
    private static SqliteConnection OpenFile(string path, SqliteOpenMode mode)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = mode, Pooling = false, ForeignKeys = true, DefaultTimeout = 5
        }.ToString());
        try { db.Open(); return db; }
        catch { db.Dispose(); throw; }
    }

    private void CreateDatabase()
    {
        using var db = OpenFile(databasePath, SqliteOpenMode.ReadWriteCreate);
        using var transaction = db.BeginTransaction();
        using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            PRAGMA application_id = {ApplicationId};
            PRAGMA user_version = 1;
            CREATE TABLE society (
                id INTEGER PRIMARY KEY CHECK (id=1), name TEXT NOT NULL,
                last_backup_path TEXT, last_backup_at TEXT);
            CREATE TABLE staff (
                id TEXT PRIMARY KEY, username TEXT NOT NULL, username_key TEXT NOT NULL UNIQUE,
                role TEXT NOT NULL CHECK (role IN ('Staff','Administrator')), password_hash TEXT NOT NULL);
            CREATE TABLE members (
                id TEXT PRIMARY KEY, member_id TEXT NOT NULL, member_key TEXT NOT NULL UNIQUE,
                full_name TEXT NOT NULL, joining_date TEXT NOT NULL, revision INTEGER NOT NULL CHECK (revision>0));
            CREATE TABLE history (
                id TEXT PRIMARY KEY, recorded_at TEXT NOT NULL, actor TEXT NOT NULL, action TEXT NOT NULL, details TEXT NOT NULL);
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public bool IsInitialized
    {
        get { using var db = Open(); return Convert.ToInt64(Scalar(db, "SELECT COUNT(*) FROM society")) == 1; }
    }
    public string SocietyName
    {
        get { using var db = Open(); return Scalar(db, "SELECT name FROM society WHERE id=1") as string ?? "Cooperative Ledger"; }
    }
    public BackupReceipt? LastBackup
    {
        get
        {
            using var db = Open();
            using var command = Command(db, "SELECT last_backup_path, last_backup_at FROM society WHERE id=1");
            using var reader = command.ExecuteReader();
            return reader.Read() && !reader.IsDBNull(0) && !reader.IsDBNull(1)
                ? new(reader.GetString(0), ParseTime(reader.GetString(1))) : null;
        }
    }

    public void Setup(string societyName, StoredAccount administrator, AuditEntry audit) => Write((db, transaction) =>
    {
        using var society = Command(db, "INSERT INTO society(id,name) VALUES(1,$name)", transaction, ("$name", societyName));
        society.ExecuteNonQuery();
        InsertAccount(db, transaction, administrator);
        InsertAudit(db, transaction, audit);
    });

    public StoredAccount? FindAccount(string username)
    {
        using var db = Open();
        using var command = Command(db, "SELECT id,username,role,password_hash FROM staff WHERE username_key=$key", null, ("$key", Key(username)));
        return ReadAccount(command);
    }
    public StoredAccount? GetAccount(Guid id)
    {
        using var db = Open();
        using var command = Command(db, "SELECT id,username,role,password_hash FROM staff WHERE id=$id", null, ("$id", id.ToString()));
        return ReadAccount(command);
    }
    private static StoredAccount? ReadAccount(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        return reader.Read() ? new(new(Guid.Parse(reader.GetString(0)), reader.GetString(1), Enum.Parse<StaffRole>(reader.GetString(2))), reader.GetString(3)) : null;
    }
    public IReadOnlyList<StaffAccount> GetStaff() { using var db = Open(); return ReadStaff(db); }
    private static List<StaffAccount> ReadStaff(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, "SELECT id,username,role FROM staff ORDER BY username_key", transaction);
        using var reader = command.ExecuteReader();
        var result = new List<StaffAccount>();
        while (reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)), reader.GetString(1), Enum.Parse<StaffRole>(reader.GetString(2))));
        return result;
    }
    public void AddStaff(StoredAccount staff, AuditEntry audit) => Write((db, transaction) =>
    {
        InsertAccount(db, transaction, staff);
        InsertAudit(db, transaction, audit);
    });
    private static void InsertAccount(SqliteConnection db, SqliteTransaction transaction, StoredAccount account)
    {
        using var command = Command(db, "INSERT INTO staff VALUES($id,$name,$key,$role,$hash)", transaction,
            ("$id", account.Account.Id.ToString()), ("$name", account.Account.Username), ("$key", Key(account.Account.Username)),
            ("$role", account.Account.Role.ToString()), ("$hash", account.PasswordHash));
        try { command.ExecuteNonQuery(); }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { throw new LedgerException("That username is already in use."); }
    }
    public void SetPassword(Guid accountId, string hash, AuditEntry audit) => Write((db, transaction) =>
    {
        using var command = Command(db, "UPDATE staff SET password_hash=$hash WHERE id=$id", transaction,
            ("$id", accountId.ToString()), ("$hash", hash));
        if (command.ExecuteNonQuery() != 1) throw new LedgerException("The staff account no longer exists.");
        InsertAudit(db, transaction, audit);
    });

    public IReadOnlyList<Member> GetMembers() { using var db = Open(); return ReadMembers(db); }
    private static List<Member> ReadMembers(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var version = Command(db, "PRAGMA user_version", transaction);
        var legacy = Convert.ToInt64(version.ExecuteScalar()) == 1;
        using var command = Command(db, "SELECT id,member_id,full_name,joining_date,revision" + (legacy ? "" : ",membership_start,membership_end,frequency,billing_basis") + " FROM members ORDER BY member_key", transaction);
        using var reader = command.ExecuteReader();
        var result = new List<Member>();
        while (reader.Read())
        {
            var joined = ReadDate(reader.GetString(3));
            var terms = legacy ? new MembershipTerms(joined, null, MembershipFrequency.Monthly, BillingBasis.Calendar)
                : new(ReadDate(reader.GetString(5)), reader.IsDBNull(6) ? null : ReadDate(reader.GetString(6)), Enum.Parse<MembershipFrequency>(reader.GetString(7)), Enum.Parse<BillingBasis>(reader.GetString(8)));
            result.Add(new(Guid.Parse(reader.GetString(0)), reader.GetString(1), reader.GetString(2), joined, reader.GetInt32(4), terms));
        }
        return result;
    }
    public Member SaveMember(Member member, AuditEntry audit)
    {
        Write((db, transaction) =>
        {
            var sql = member.Revision == 0
                ? "INSERT INTO members VALUES($id,$number,$key,$name,$date,1,$start,$end,$frequency,$basis)"
                : "UPDATE members SET member_id=$number,member_key=$key,full_name=$name,joining_date=$date,revision=revision+1,membership_start=$start,membership_end=$end,frequency=$frequency,billing_basis=$basis WHERE id=$id AND revision=$revision";
            using var command = Command(db, sql, transaction, ("$id", member.Id.ToString()), ("$number", member.MemberId),
                ("$key", Key(member.MemberId)), ("$name", member.FullName), ("$date", Date(member.JoiningDate)), ("$revision", member.Revision),
                ("$start", Date(member.Terms.StartDate)), ("$end", member.Terms.EndDate is { } end ? Date(end) : DBNull.Value),
                ("$frequency", member.Terms.Frequency.ToString()), ("$basis", member.Terms.Basis.ToString()));
            try
            {
                if (command.ExecuteNonQuery() != 1) throw new LedgerException("This member changed since you opened it. Refresh before editing again.");
            }
            catch (SqliteException e) when (e.SqliteErrorCode == 19) { throw new LedgerException("That Member ID is already in use."); }
            InsertAudit(db, transaction, audit);
        });
        return member with { Revision = member.Revision + 1 };
    }

    public BackupReceipt Backup(string destination, DateTimeOffset now)
    {
        destination = Path.GetFullPath(destination);
        if (File.Exists(destination)) throw new LedgerException("Choose a new backup filename. Existing files are preserved.");
        if (!Directory.Exists(Path.GetDirectoryName(destination))) throw new LedgerException("The backup folder is unavailable. Connect the drive or choose another folder.");
        var temporary = destination + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var db = Open())
            using (var target = OpenFile(temporary, SqliteOpenMode.ReadWriteCreate))
            {
                db.BackupDatabase(target);
                Validate(target, requireSetup: true);
            }
            File.Move(temporary, destination);
            Write((db, transaction) =>
            {
                using var command = Command(db, "UPDATE society SET last_backup_path=$path,last_backup_at=$at WHERE id=1", transaction,
                    ("$path", destination), ("$at", now.ToString("O")));
                command.ExecuteNonQuery();
            });
            return new(destination, now);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public RestoreReceipt Restore(string source)
    {
        source = Path.GetFullPath(source);
        if (string.Equals(source, databasePath, StringComparison.OrdinalIgnoreCase)) throw new LedgerException("Choose a backup file, not the current database.");
        if (!File.Exists(source)) throw new LedgerException("The backup file was not found.");
        var staged = Path.Combine(Path.GetDirectoryName(databasePath)!, $"restore-{Guid.NewGuid():N}.sqlite");
        try
        {
            using (var candidate = OpenFile(source, SqliteOpenMode.ReadOnly))
            {
                Validate(candidate, requireSetup: true, allowLegacy: true);
                using var target = OpenFile(staged, SqliteOpenMode.ReadWriteCreate);
                candidate.BackupDatabase(target);
                UpgradeToCurrent(target);
                Validate(target, requireSetup: true);
            }
            var safetyFolder = Path.Combine(Path.GetDirectoryName(databasePath)!, "BeforeRestore");
            Directory.CreateDirectory(safetyFolder);
            var safety = Path.Combine(safetyFolder, $"ledger-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.sqlite");
            // No pooled or live connections remain. Replace keeps the old database as a safety copy.
            File.Replace(staged, databasePath, safety);
            return new(safety);
        }
        catch (SqliteException) { throw new LedgerException("This file is not a readable Cooperative Ledger backup. The current ledger was preserved."); }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }

    public ExportSnapshot ReadExport(DateTimeOffset now)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction(deferred: true);
        var result = ReadExport(db, transaction, now);
        transaction.Commit();
        return result;
    }

    private static ExportSnapshot ReadExport(SqliteConnection db, SqliteTransaction transaction, DateTimeOffset now)
    {
        using var society = Command(db, "SELECT name FROM society WHERE id=1", transaction);
        var name = (string)society.ExecuteScalar()!;
        var members = ReadMembers(db, transaction);
        var staff = ReadStaff(db, transaction);
        var history = new List<AuditEntry>();
        using (var command = Command(db, "SELECT id,recorded_at,actor,action,details FROM history ORDER BY recorded_at,id", transaction))
        using (var reader = command.ExecuteReader())
            while (reader.Read()) history.Add(new(Guid.Parse(reader.GetString(0)), ParseTime(reader.GetString(1)), reader.GetString(2), reader.GetString(3), reader.GetString(4)));
        var fees = ReadFees(db, transaction); var assessments = ReadAssessments(db, transaction); var payments = ReadPayments(db, transaction);
        var loans = ReadLoans(db, transaction);
        var loanEntries = ReadLoanEntries(db, transaction);
        var savings = ReadSavings(db, transaction);
        return new(name, now, members, staff, history, fees, assessments, payments, loans, loanEntries, savings.Changes);
    }

    private static void Validate(SqliteConnection db, bool requireSetup, bool allowLegacy = false)
    {
        try
        {
            if (Convert.ToInt64(Scalar(db, "PRAGMA application_id")) != ApplicationId)
                throw new LedgerException("This is not a Cooperative Ledger database.");
            var version = Convert.ToInt64(Scalar(db, "PRAGMA user_version"));
            if (version != SchemaVersion && !(allowLegacy && version is 1 or 2 or 3 or 4))
                throw new LedgerException("This database uses an unsupported version. Use the matching application version.");
            if (Scalar(db, "PRAGMA integrity_check") as string != "ok") throw new LedgerException("The database failed its integrity check.");
            using (var command = Command(db, "PRAGMA foreign_key_check"))
            using (var reader = command.ExecuteReader())
                if (reader.Read()) throw new LedgerException("The database contains broken record references.");
            using (var command = Command(db, "SELECT name,last_backup_path,last_backup_at FROM society WHERE id=1"))
            using (var reader = command.ExecuteReader())
            {
                if (!reader.Read()) { if (requireSetup) throw new LedgerException("This backup has no configured society."); }
                else if (string.IsNullOrWhiteSpace(reader.GetString(0))) throw new LedgerException("This backup has no society name.");
            }
            var staff = ReadStaff(db);
            if (requireSetup && !staff.Any(s => s.Role == StaffRole.Administrator)) throw new LedgerException("This backup has no administrator account.");
            if (staff.Any(s => string.IsNullOrWhiteSpace(s.Username) || !Enum.IsDefined(s.Role))) throw new LedgerException("This database contains an invalid staff account.");
            var members = ReadMembers(db);
            if (members.Any(m => string.IsNullOrWhiteSpace(m.MemberId) || string.IsNullOrWhiteSpace(m.FullName) || m.Revision < 1)) throw new LedgerException("This database contains an invalid member record.");
            if (version >= 2) ValidateDues(db);
            if (version >= 3) ValidateLoans(db);
            if (version >= 4) ValidateLoanEntries(db);
            if (version >= 5) ValidateSavingsMembers(ReadSavings(db), members);
            using (var history = Command(db, "SELECT id,recorded_at,actor,action,details FROM history"))
            using (var reader = history.ExecuteReader())
                while (reader.Read())
                {
                    _ = Guid.Parse(reader.GetString(0)); _ = ParseTime(reader.GetString(1));
                    for (var i = 2; i < 5; i++) _ = reader.GetString(i);
                }
            // Verify credential, normalized-key and history columns, even in empty tables.
            using var shape = Command(db, "SELECT s.password_hash,s.username_key,m.member_key,h.id,h.recorded_at,h.actor,h.action,h.details FROM staff s LEFT JOIN members m ON 0 LEFT JOIN history h ON 0 LIMIT 1");
            using var ignored = shape.ExecuteReader();
        }
        catch (Exception e) when (e is SqliteException or FormatException or ArgumentException or InvalidCastException or OverflowException)
        {
            throw new LedgerException("This database is damaged or does not match the supported ledger format.");
        }
    }

    private void Write(Action<SqliteConnection, SqliteTransaction> write)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        write(db, transaction);
        transaction.Commit();
    }
    private static void InsertAudit(SqliteConnection db, SqliteTransaction transaction, AuditEntry audit)
    {
        using var command = Command(db, "INSERT INTO history VALUES($id,$at,$actor,$action,$details)", transaction,
            ("$id", audit.Id.ToString()), ("$at", audit.RecordedAt.ToString("O")), ("$actor", audit.Actor), ("$action", audit.Action), ("$details", audit.Details));
        command.ExecuteNonQuery();
    }
    private static string Key(string text) => text.Trim().ToUpperInvariant();
    private static DateTimeOffset ParseTime(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    private static object? Scalar(SqliteConnection db, string sql) { using var command = Command(db, sql); return command.ExecuteScalar(); }
    private static SqliteCommand Command(SqliteConnection db, string sql, SqliteTransaction? transaction = null, params (string Name, object Value)[] parameters)
    {
        var command = db.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }
}
