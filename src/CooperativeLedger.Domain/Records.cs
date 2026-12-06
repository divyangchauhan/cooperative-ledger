namespace CooperativeLedger.Domain;

public enum StaffRole { Staff, Administrator }

public sealed record Member(Guid Id, string MemberId, string FullName, DateOnly JoiningDate, int Revision, MembershipTerms? Membership = null)
{
    public MembershipTerms Terms => Membership ?? new(JoiningDate, null, MembershipFrequency.Monthly, BillingBasis.Calendar);
}
public sealed record StaffAccount(Guid Id, string Username, StaffRole Role);
public sealed record AuditEntry(Guid Id, DateTimeOffset RecordedAt, string Actor, string Action, string Details);
public sealed record ExportSnapshot(string SocietyName, DateTimeOffset ExportedAt,
    IReadOnlyList<Member> Members, IReadOnlyList<StaffAccount> Staff, IReadOnlyList<AuditEntry> History,
    IReadOnlyList<FeePolicy>? Fees = null, IReadOnlyList<DuesAssessment>? Assessments = null, IReadOnlyList<DuesPayment>? Payments = null,
    IReadOnlyList<LoanRecord>? Loans = null, IReadOnlyList<LoanEntry>? LoanEntries = null,
    IReadOnlyList<SavingsChange>? Savings = null);
public sealed record BackupReceipt(string Path, DateTimeOffset CreatedAt);
public sealed record RestoreReceipt(string PreviousDatabasePath);

public sealed class LedgerException(string message) : Exception(message);
