using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed partial class LedgerApplication
{
    public Member SetMembership(Guid session, Guid memberId, MembershipTerms membership, int revision)
    {
        lock (gate)
        {
            Authorize(session);
            var member = store.GetMembers().SingleOrDefault(m => m.Id == memberId) ?? throw new LedgerException("Select an existing member.");
            return SaveMember(session, memberId, member.MemberId, member.FullName, member.JoiningDate, revision, membership);
        }
    }

    public IReadOnlyList<FeePolicy> GetFeePolicies(Guid session)
    {
        lock (gate) { Authorize(session); return store.GetFeePolicies(); }
    }

    public void AddFeePolicy(Guid session, DateOnly effectiveFrom, decimal monthlyFee, decimal yearlyFee, int dueDay, JoiningChargeMode joiningMode)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true);
            if (dueDay is < 1 or > 31 || !Enum.IsDefined(joiningMode)) throw new LedgerException("Choose a due day from 1 to 31 and a joining policy.");
            var policy = new FeePolicy(Guid.NewGuid(), effectiveFrom, MembershipDues.ToPaise(monthlyFee, true), MembershipDues.ToPaise(yearlyFee, true), dueDay, joiningMode);
            store.AddFeePolicy(policy, Audit(actor.Username, "Fee policy added", JsonSerializer.Serialize(policy)));
        }
    }

    public DuesQuote PreviewDues(Guid session, Guid memberId, DateOnly dateInPeriod)
    {
        lock (gate)
        {
            Authorize(session);
            var member = store.GetMembers().SingleOrDefault(m => m.Id == memberId) ?? throw new LedgerException("Select a member.");
            return MembershipDues.Quote(member, dateInPeriod, store.GetFeePolicies());
        }
    }

    public DuesAssessment GenerateDues(Guid session, Guid memberId, DateOnly dateInPeriod)
    {
        lock (gate)
        {
            var actor = Authorize(session);
            var quote = PreviewDues(session, memberId, dateInPeriod);
            var dueDate = MembershipDues.DueDate(store.GetMembers().Single(m => m.Id == memberId).Terms, quote.Period, quote.Policy);
            var assessment = new DuesAssessment(Guid.NewGuid(), memberId, quote.Policy.Id, quote.Period.Start, quote.Period.End,
                dueDate, quote.AmountPaise, JsonSerializer.Serialize(new { Version = "calendar-days-v1", quote.ActiveDays, quote.PeriodDays, quote.Policy.JoiningMode,
                    Rounding = "nearest paisa, halves up", Membership = store.GetMembers().Single(m => m.Id == memberId).Terms }), time.GetUtcNow());
            return store.PostAssessment(assessment, Audit(actor.Username, "Dues assessed", JsonSerializer.Serialize(assessment)));
        }
    }

    public DuesPayment RecordDuesPayment(Guid session, Guid requestId, Guid assessmentId, DateOnly receivedOn, decimal amount, string reference)
    {
        lock (gate)
        {
            var actor = Authorize(session);
            if (requestId == Guid.Empty) throw new LedgerException("A payment reference is required for safe retries.");
            reference = reference.Trim();
            if (reference.Length > 200 || reference.Any(char.IsControl)) throw new LedgerException("Use a payment reference of at most 200 characters.");
            var payment = new DuesPayment(requestId, assessmentId, receivedOn, MembershipDues.ToPaise(amount), reference, time.GetUtcNow());
            return store.PostPayment(payment, Audit(actor.Username, "Dues payment recorded", JsonSerializer.Serialize(payment)));
        }
    }

    public IReadOnlyList<DuesBalance> GetDues(Guid session, DateOnly asOf)
    {
        lock (gate)
        {
            Authorize(session);
            var members = store.GetMembers().ToDictionary(m => m.Id);
            var payments = store.GetPayments().Where(p => p.ReceivedOn <= asOf).GroupBy(p => p.AssessmentId).ToDictionary(g => g.Key, g => g.Sum(p => p.AmountPaise));
            return store.GetAssessments().Select(a =>
            {
                var member = members[a.MemberId]; var paid = payments.GetValueOrDefault(a.Id); var outstanding = a.AmountPaise - paid;
                return new DuesBalance(a, member.MemberId, member.FullName, paid, outstanding, a.DueDate < asOf ? outstanding : 0);
            }).OrderBy(b => b.MemberId, StringComparer.OrdinalIgnoreCase).ThenBy(b => b.Assessment.PeriodStart).ToArray();
        }
    }

    private static void ValidateMembership(MembershipTerms membership, DateOnly joiningDate)
    {
        if (membership.StartDate < joiningDate) throw new LedgerException($"Membership start cannot be before the joining date, {joiningDate:dd MMM yyyy}.");
        if (membership.EndDate < membership.StartDate) throw new LedgerException("Membership end must be on or after its start date.");
        if (!Enum.IsDefined(membership.Frequency) || !Enum.IsDefined(membership.Basis)) throw new LedgerException("Choose a supported billing frequency and basis.");
    }
}
