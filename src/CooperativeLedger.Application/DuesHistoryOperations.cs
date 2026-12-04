using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed partial class LedgerApplication
{
    // Reading history never creates assessments. Missing periods are proposals under
    // the member's current terms; posted amounts always come from the ledger.
    public IReadOnlyList<DuesHistoryRow> GetDuesHistory(Guid session, Guid memberId, DateOnly asOf)
    {
        lock (gate)
        {
            Authorize(session);
            if (asOf.Year is < 1900 or > 9998) throw new LedgerException("Choose a balance year between 1900 and 9998.");
            var member = store.GetMembers().SingleOrDefault(m => m.Id == memberId) ?? throw new LedgerException("Select an existing member.");
            var allPosted = GetDues(session, asOf).Where(b => b.Assessment.MemberId == memberId).ToArray();
            var rows = allPosted.Where(b => b.Assessment.PeriodStart <= asOf)
                .Select(b => new DuesHistoryRow(new(b.Assessment.PeriodStart, b.Assessment.PeriodEnd), b.DueDate, b)).ToList();
            var policies = store.GetFeePolicies();
            var last = member.Terms.EndDate is {} end && end < asOf ? end : asOf;
            var cursor = member.Terms.StartDate;
            while (cursor <= last)
            {
                var period = MembershipDues.PeriodContaining(member.Terms, cursor);
                var overlaps = allPosted.Where(b => b.Assessment.PeriodStart <= period.End && b.Assessment.PeriodEnd >= period.Start).ToArray();
                if (!overlaps.Any(b => b.Assessment.PeriodStart == period.Start && b.Assessment.PeriodEnd == period.End))
                {
                    if (overlaps.Length > 0)
                        rows.Add(new(period, null, null, Issue: UnpostedDuesIssue.OverlappingCharge));
                    else if (!policies.Any(p => p.EffectiveFrom <= period.Start))
                        rows.Add(new(period, null, null, Issue: UnpostedDuesIssue.MissingFee));
                    else
                    {
                        var quote = MembershipDues.Quote(member, cursor, policies);
                        rows.Add(new(period, MembershipDues.DueDate(member.Terms, period, quote.Policy), null, quote.AmountPaise));
                    }
                }
                if (period.End >= last) break;
                cursor = period.End.AddDays(1);
            }
            return rows.OrderBy(r => r.BillingPeriod.Start).ThenBy(r => r.Posted is null).ToArray();
        }
    }
}
