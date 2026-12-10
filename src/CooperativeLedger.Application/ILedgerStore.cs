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
    string ImportRecords(ExportSnapshot records, string expectedFingerprint, AuditEntry audit);
    IReadOnlyList<FeePolicy> GetFeePolicies();
    void AddFeePolicy(FeePolicy policy, AuditEntry audit);
    IReadOnlyList<DuesAssessment> GetAssessments();
    IReadOnlyList<DuesPayment> GetPayments();
    DuesAssessment PostAssessment(DuesAssessment assessment, AuditEntry audit);
    DuesPayment PostPayment(DuesPayment payment, AuditEntry audit);
    IReadOnlyList<LoanRecord> GetLoans();
    LoanRecord AddLoan(LoanRecord loan, AuditEntry audit);
    void EnableLoanCalculations(Guid loanId, AuditEntry audit);
    IReadOnlyList<LoanEntry> GetLoanEntries(Guid loanId);
    void AppendLoanEntries(Guid loanId, int expectedCount, IReadOnlyList<LoanEntry> entries, AuditEntry audit);
    SavingsBook GetSavings();
    void AppendSavings(SavingsChange change, int expectedCount, AuditEntry audit);
}

public interface ILedgerExporter
{
    void Export(ExportSnapshot snapshot, string destination);
}
