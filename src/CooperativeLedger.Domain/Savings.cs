using System.Text.Json.Serialization;

namespace CooperativeLedger.Domain;

public enum SavingsTransactionKind { Deposit, Withdrawal }
public sealed record SavingsAccount(Guid Id, Guid MemberId, DateOnly OpenedOn);
public sealed record SavingsPolicy(Guid Id, Guid SchemeId, string Name, DateOnly EffectiveMonth,
    long MonthlyPaise, int DueDay, decimal AnnualRatePercent)
{
    public decimal MonthlyAmount => MonthlyPaise / 100m;
    public string Description => $"{Name} · {EffectiveMonth:MMM yyyy} · INR {MonthlyAmount:N2} · day {DueDay} · {AnnualRatePercent}% p.a.";
}
public sealed record SavingsEnrollment(Guid Id, Guid AccountId, Guid SchemeId, DateOnly FirstMonth);
public sealed record SavingsAllocation(DateOnly Month, Guid PolicyId, long AmountPaise);
public sealed record SavingsTransaction(Guid Id, Guid AccountId, DateOnly Date, SavingsTransactionKind Kind,
    long AmountPaise, string Reference, IReadOnlyList<SavingsAllocation> Allocations)
{
    public decimal Amount => AmountPaise / 100m;
}
// One append-only record per action, saved together with its operator audit entry.
public sealed record SavingsChange(SavingsAccount? Account = null, SavingsPolicy? Policy = null,
    SavingsEnrollment? Enrollment = null, SavingsTransaction? Transaction = null)
{
    [JsonIgnore] public Guid Id => Account?.Id ?? Policy?.Id ?? Enrollment?.Id ?? Transaction?.Id ?? Guid.Empty;
}
public sealed record SavingsContribution(DateOnly Month, DateOnly DueDate, long RequiredPaise, long PaidPaise, DateOnly AsOf)
{
    public decimal Required => RequiredPaise / 100m;
    public decimal Paid => PaidPaise / 100m;
    public decimal Pending => (RequiredPaise - PaidPaise) / 100m;
    public string Status => Pending == 0 ? Month > AsOf ? "Prepaid" : "Paid" : DueDate < AsOf ? "Overdue" : Month > AsOf ? "Future" : "Due this month";
}

public sealed class SavingsBook
{
    private readonly List<SavingsChange> changes = [];
    private readonly List<SavingsAccount> accounts = [];
    private readonly List<SavingsPolicy> policies = [];
    private readonly List<SavingsEnrollment> enrollments = [];
    private readonly List<SavingsTransaction> transactions = [];
    public IReadOnlyList<SavingsChange> Changes => changes.AsReadOnly();
    public IReadOnlyList<SavingsAccount> Accounts => accounts.AsReadOnly();
    public IReadOnlyList<SavingsPolicy> Policies => policies.AsReadOnly();
    public IReadOnlyList<SavingsEnrollment> Enrollments => enrollments.AsReadOnly();
    public IReadOnlyList<SavingsTransaction> Transactions => transactions.AsReadOnly();

    public SavingsBook(IEnumerable<SavingsChange>? history = null)
    {
        foreach (var change in history ?? []) Append(change);
    }
    public static DateOnly Month(DateOnly date) => new(date.Year, date.Month, 1);
    public static long Money(decimal amount)
    {
        if (amount <= 0 || amount > 1_000_000_000m || decimal.Round(amount, 2) != amount)
            throw new LedgerException("Enter a positive amount up to INR 1,000,000,000 with at most two decimal places.");
        return checked((long)(amount * 100m));
    }
    public SavingsPolicy PolicyFor(Guid schemeId, DateOnly month) => policies.Where(p => p.SchemeId == schemeId && p.EffectiveMonth <= month)
        .OrderByDescending(p => p.EffectiveMonth).FirstOrDefault() ?? throw new LedgerException("No savings policy covers the first contribution month.");
    public long BalancePaise(Guid accountId, DateOnly asOf) => checked(transactions.Where(t => t.AccountId == accountId && t.Date <= asOf)
        .Sum(t => t.Kind == SavingsTransactionKind.Deposit ? t.AmountPaise : -t.AmountPaise));

    public IReadOnlyList<SavingsAllocation> Allocate(Guid accountId, long amount)
    {
        var enrollment = enrollments.SingleOrDefault(e => e.AccountId == accountId);
        if (enrollment is null) return [];
        var paid = transactions.Where(t => t.AccountId == accountId).SelectMany(t => t.Allocations)
            .GroupBy(a => a.Month).ToDictionary(g => g.Key, g => g.Sum(a => a.AmountPaise));
        var result = new List<SavingsAllocation>(); var month = enrollment.FirstMonth;
        while (amount > 0)
        {
            if (result.Count >= 1200) throw new LedgerException("This deposit would prepay more than 100 years. Review the amount and scheme.");
            var policy = PolicyFor(enrollment.SchemeId, month);
            var remaining = policy.MonthlyPaise - paid.GetValueOrDefault(month);
            if (remaining > 0)
            {
                var part = Math.Min(amount, remaining); result.Add(new(month, policy.Id, part)); amount -= part;
            }
            if (amount > 0)
            {
                if (month.Year == 9999 && month.Month == 12) throw new LedgerException("The deposit exceeds the supported contribution calendar.");
                month = month.AddMonths(1);
            }
        }
        return result;
    }

    public IReadOnlyList<SavingsContribution> Contributions(Guid accountId, DateOnly asOf)
    {
        var enrollment = enrollments.SingleOrDefault(e => e.AccountId == accountId);
        if (enrollment is null) return [];
        var paid = transactions.Where(t => t.AccountId == accountId && t.Date <= asOf).SelectMany(t => t.Allocations)
            .GroupBy(a => a.Month).ToDictionary(g => g.Key, g => g.Sum(a => a.AmountPaise));
        var last = paid.Keys.Append(Month(asOf)).Max(); var rows = new List<SavingsContribution>();
        for (var month = enrollment.FirstMonth; month <= last;)
        {
            var policy = PolicyFor(enrollment.SchemeId, month);
            rows.Add(new(month, new(month.Year, month.Month, policy.DueDay), policy.MonthlyPaise, paid.GetValueOrDefault(month), asOf));
            if (month.Year == 9999 && month.Month == 12) break;
            month = month.AddMonths(1);
        }
        return rows;
    }

    public void Append(SavingsChange change)
    {
        if (change is null || new object?[] { change.Account, change.Policy, change.Enrollment, change.Transaction }.Count(x => x is not null) != 1
            || change.Id == Guid.Empty || changes.Any(c => c.Id == change.Id)) throw new LedgerException("Invalid or duplicate savings record.");
        if (change.Account is {} account)
        {
            if (account.MemberId == Guid.Empty || accounts.Any(a => a.MemberId == account.MemberId)) throw new LedgerException("This member already has a savings account.");
            accounts.Add(account);
        }
        if (change.Policy is {} policy)
        {
            if (policy.SchemeId == Guid.Empty || string.IsNullOrWhiteSpace(policy.Name) || policy.Name.Length > 100 || policy.Name.Any(char.IsControl)
                || policy.MonthlyPaise <= 0 || policy.MonthlyPaise > 100_000_000_000 || policy.EffectiveMonth.Day != 1
                || policy.DueDay is < 1 or > 28 || policy.AnnualRatePercent < 0 || policy.AnnualRatePercent > 100
                || decimal.Round(policy.AnnualRatePercent, 4) != policy.AnnualRatePercent)
                throw new LedgerException("Use a scheme name, a first-of-month effective date, positive monthly amount, due day 1 to 28 and annual rate 0 to 100 with at most four decimal places.");
            var previous = policies.Where(p => p.SchemeId == policy.SchemeId).ToArray();
            if (previous.Any(p => p.Name != policy.Name || p.EffectiveMonth >= policy.EffectiveMonth))
                throw new LedgerException("Keep the scheme name and choose an effective month after its existing policy versions.");
            if (policies.Any(p => p.SchemeId != policy.SchemeId && p.Name.Equals(policy.Name, StringComparison.OrdinalIgnoreCase)))
                throw new LedgerException("That savings scheme name is already in use.");
            var affectedAccounts = enrollments.Where(e => e.SchemeId == policy.SchemeId).Select(e => e.AccountId).ToHashSet();
            if (transactions.Where(t => affectedAccounts.Contains(t.AccountId)).SelectMany(t => t.Allocations).Any(a => a.Month >= policy.EffectiveMonth))
                throw new LedgerException("This change overlaps a paid or prepaid contribution. Choose an effective month after all allocated contributions.");
            policies.Add(policy);
        }
        if (change.Enrollment is {} enrollment)
        {
            var owner = accounts.SingleOrDefault(a => a.Id == enrollment.AccountId) ?? throw new LedgerException("Open a savings account first.");
            if (enrollment.FirstMonth.Day != 1 || enrollment.FirstMonth < Month(owner.OpenedOn)) throw new LedgerException("Choose a first contribution month on or after the account's opening month.");
            if (enrollments.Any(e => e.AccountId == enrollment.AccountId)) throw new LedgerException("This account is already enrolled. Scheme transfers are not available yet.");
            _ = PolicyFor(enrollment.SchemeId, enrollment.FirstMonth);
            enrollments.Add(enrollment);
        }
        if (change.Transaction is {} entry)
        {
            var owner = accounts.SingleOrDefault(a => a.Id == entry.AccountId) ?? throw new LedgerException("Open a savings account first.");
            if (!Enum.IsDefined(entry.Kind) || entry.AmountPaise <= 0 || entry.AmountPaise > 100_000_000_000 || entry.Allocations is null
                || entry.Reference is null || entry.Reference.Length > 200 || entry.Reference.Any(char.IsControl)) throw new LedgerException("Invalid savings transaction.");
            if (entry.Date < owner.OpenedOn || transactions.Any(t => t.AccountId == entry.AccountId && t.Date > entry.Date))
                throw new LedgerException("Enter transactions in date order, on or after the account opening date. Backdated corrections are not available yet.");
            if (entry.Kind == SavingsTransactionKind.Withdrawal && entry.AmountPaise > BalancePaise(entry.AccountId, entry.Date))
                throw new LedgerException("The withdrawal exceeds this account's available savings balance.");
            var expected = entry.Kind == SavingsTransactionKind.Deposit ? Allocate(entry.AccountId, entry.AmountPaise) : [];
            if (!entry.Allocations.SequenceEqual(expected)) throw new LedgerException("Savings contribution allocations do not match the recorded policy.");
            transactions.Add(entry);
        }
        changes.Add(change);
    }
}
