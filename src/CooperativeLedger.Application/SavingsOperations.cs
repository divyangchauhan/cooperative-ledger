using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed record MemberSavings(SavingsAccount? Account, SavingsEnrollment? Enrollment, SavingsPolicy? Policy,
    decimal Balance, IReadOnlyList<SavingsTransaction> Transactions, IReadOnlyList<SavingsContribution> Contributions,
    DateOnly AsOf)
{
    public decimal Pending => Contributions.Where(c => c.Month <= AsOf).Sum(c => c.Pending);
    public decimal Overdue => Contributions.Where(c => c.DueDate < AsOf).Sum(c => c.Pending);
    public decimal Prepaid => Contributions.Where(c => c.Month > AsOf).Sum(c => c.Paid);
}

public sealed partial class LedgerApplication
{
    public IReadOnlyList<SavingsPolicy> GetSavingsPolicies(Guid session)
    { lock (gate) { Authorize(session); return store.GetSavings().Policies; } }

    public SavingsAccount OpenSavingsAccount(Guid session, Guid memberId, DateOnly openedOn)
    {
        lock (gate)
        {
            var actor = Authorize(session); var book = store.GetSavings();
            var member = store.GetMembers().SingleOrDefault(m => m.Id == memberId) ?? throw new LedgerException("Select an existing member.");
            var existing = book.Accounts.SingleOrDefault(a => a.MemberId == memberId);
            if (existing is not null) return existing;
            if (openedOn < member.JoiningDate || openedOn > Today) throw new LedgerException("Account opening must be between the member's joining date and today.");
            var account = new SavingsAccount(Guid.NewGuid(), memberId, openedOn);
            SaveSavings(book, new(Account: account), actor, "Savings account opened"); return account;
        }
    }

    public SavingsPolicy SaveSavingsPolicy(Guid session, Guid? schemeId, string name, DateOnly effectiveMonth,
        decimal monthlyAmount, int dueDay, decimal annualRate)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true); var book = store.GetSavings();
            if (schemeId is {} id)
            {
                var existing = book.Policies.FirstOrDefault(p => p.SchemeId == id) ?? throw new LedgerException("Select an existing savings scheme.");
                name = existing.Name;
                if (effectiveMonth <= SavingsBook.Month(Today)) throw new LedgerException("Changed policy terms must start in a future month.");
            }
            var policy = new SavingsPolicy(Guid.NewGuid(), schemeId ?? Guid.NewGuid(), Required(name, "Scheme name", 100),
                effectiveMonth, SavingsBook.Money(monthlyAmount), dueDay, annualRate);
            SaveSavings(book, new(Policy: policy), actor, "Savings policy added"); return policy;
        }
    }

    public void EnrollSavings(Guid session, Guid accountId, Guid schemeId, DateOnly firstMonth)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true); var book = store.GetSavings();
            var existing = book.Enrollments.SingleOrDefault(e => e.AccountId == accountId);
            if (existing is not null && existing.SchemeId == schemeId && existing.FirstMonth == firstMonth) return;
            SaveSavings(book, new(Enrollment: new(Guid.NewGuid(), accountId, schemeId, firstMonth)), actor, "Member enrolled in savings scheme");
        }
    }

    public SavingsTransaction RecordSavingsTransaction(Guid session, Guid requestId, Guid accountId, DateOnly date,
        SavingsTransactionKind kind, decimal amount, string reference)
    {
        lock (gate)
        {
            var actor = Authorize(session); var book = store.GetSavings(); var paise = SavingsBook.Money(amount); reference = reference.Trim();
            if (requestId == Guid.Empty) throw new LedgerException("A transaction identifier is required for safe retries.");
            if (date > Today) throw new LedgerException("A savings transaction cannot be dated in the future.");
            var retry = book.Transactions.SingleOrDefault(t => t.Id == requestId);
            if (retry is not null)
            {
                if (retry.AccountId != accountId || retry.Date != date || retry.Kind != kind || retry.AmountPaise != paise || retry.Reference != reference)
                    throw new LedgerException("This transaction request was already used for different details.");
                return retry;
            }
            var allocations = kind == SavingsTransactionKind.Deposit ? book.Allocate(accountId, paise) : [];
            var entry = new SavingsTransaction(requestId, accountId, date, kind, paise, reference, allocations);
            SaveSavings(book, new(Transaction: entry), actor, "Savings " + kind.ToString().ToLowerInvariant()); return entry;
        }
    }

    public MemberSavings GetMemberSavings(Guid session, Guid memberId, DateOnly asOf)
    {
        lock (gate)
        {
            Authorize(session);
            if (!store.GetMembers().Any(m => m.Id == memberId)) throw new LedgerException("Select an existing member.");
            var book = store.GetSavings(); var account = book.Accounts.SingleOrDefault(a => a.MemberId == memberId && a.OpenedOn <= asOf);
            if (account is null) return new(null, null, null, 0, [], [], asOf);
            var enrollment = book.Enrollments.SingleOrDefault(e => e.AccountId == account.Id);
            var policy = enrollment is null ? null : book.PolicyFor(enrollment.SchemeId, asOf < enrollment.FirstMonth ? enrollment.FirstMonth : SavingsBook.Month(asOf));
            return new(account, enrollment, policy, book.BalancePaise(account.Id, asOf) / 100m,
                book.Transactions.Where(t => t.AccountId == account.Id && t.Date <= asOf).ToArray(), book.Contributions(account.Id, asOf), asOf);
        }
    }

    private DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    private void SaveSavings(SavingsBook book, SavingsChange change, StaffAccount actor, string action)
    {
        var count = book.Changes.Count; book.Append(change);
        store.AppendSavings(change, count, Audit(actor.Username, action, JsonSerializer.Serialize(change)));
    }
}
