using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

// WPF never receives credentials. This contract belongs to the application/persistence seam.
public sealed record StoredAccount(StaffAccount Account, string PasswordHash);

public interface ILedgerStore
{
    bool IsInitialized { get; }
    string SocietyName { get; }
    BackupReceipt? LastBackup { get; }
    void Setup(string societyName, StoredAccount administrator, AuditEntry audit);
    StoredAccount? FindAccount(string username);
    StoredAccount? GetAccount(Guid id);
    IReadOnlyList<StaffAccount> GetStaff();
    void AddStaff(StoredAccount staff, AuditEntry audit);
    void SetPassword(Guid accountId, string hash, AuditEntry audit);
    IReadOnlyList<Member> GetMembers();
    Member SaveMember(Member member, AuditEntry audit);
    BackupReceipt Backup(string destination, DateTimeOffset now);
    RestoreReceipt Restore(string source);
    ExportSnapshot ReadExport(DateTimeOffset now);
}

public interface ILedgerExporter
{
    void Export(ExportSnapshot snapshot, string destination);
}
