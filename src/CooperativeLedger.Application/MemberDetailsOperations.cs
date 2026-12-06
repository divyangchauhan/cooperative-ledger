using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed record MemberLoanDetails(LoanListItem Item, LoanBalances? Balances, DateOnly? InterestThrough)
{
    public string Reference => Item.Reference;
    public decimal OriginalPrincipal => Item.OriginalPrincipal;
    public decimal AnnualRatePercent => Item.AnnualRatePercent;
    public DateOnly DisbursedOn => Item.DisbursedOn;
    public decimal? Principal => Balances?.Principal;
    public decimal? PostedInterest => Balances?.PostedInterest;
    public decimal? Overdue => Balances?.Overdue;
    public string Status => Balances is null ? "Not calculated" : InterestThrough is {} date ? $"Interest through {date:dd MMM yyyy}" : "No interest posted";
}
public sealed record MemberDetails(Member Member, DateOnly AsOf, IReadOnlyList<DuesHistoryRow> Dues, IReadOnlyList<MemberLoanDetails> Loans, MemberSavings Savings)
{
    public DuesHistorySummary DuesSummary => DuesHistorySummary.From(Dues);
}
public sealed partial class LedgerApplication
{
    public MemberDetails GetMemberDetails(Guid session, Guid memberId, DateOnly asOf)
    {
        lock (gate)
        {
            Authorize(session);
            var member = store.GetMembers().SingleOrDefault(m => m.Id == memberId) ?? throw new LedgerException("Select an existing member.");
            var dues = GetDuesHistory(session, memberId, asOf);
            var loans = SearchLoans(session).Where(l => l.Loan.MemberId == memberId && l.DisbursedOn <= asOf).Select(item =>
            {
                var entries = store.GetLoanEntries(item.Loan.Id);
                var balances = item.Loan.CalculationRulesVersion == MonthlyLoans.Policy ? new MonthlyLoans(item.Loan, entries).Balances(asOf) : null;
                var last = entries.LastOrDefault(e => e.Kind == LoanEntryKind.Interest && e.Date <= asOf)?.Date;
                return new MemberLoanDetails(item, balances, last);
            }).ToArray();
            return new(member, asOf, dues, loans, GetMemberSavings(session, memberId, asOf));
        }
    }
}
