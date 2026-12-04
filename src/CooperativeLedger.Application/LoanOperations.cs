using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed partial class LedgerApplication
{
    public LoanRecord RecordLoan(Guid session, Guid requestId, Guid memberId, string reference, decimal originalPrincipal,
        decimal annualRatePercent, DateOnly approvedOn, DateOnly disbursedOn, LoanFrequency repaymentFrequency,
        LoanFrequency interestPostingFrequency = LoanFrequency.Monthly, DateOnly? firstInstallmentOn = null,
        decimal? agreedInstallment = null, string notes = "")
    {
        lock (gate)
        {
            var actor = Authorize(session);
            if (!store.GetMembers().Any(m => m.Id == memberId)) throw new LedgerException("Select an existing member for this loan.");
            if (disbursedOn > DateOnly.FromDateTime(time.GetLocalNow().DateTime)) throw new LedgerException("Only record loans that have already been disbursed.");
            var loan = new LoanRecord(requestId, memberId, reference.Trim(), LoanAmount(originalPrincipal), annualRatePercent,
                approvedOn, disbursedOn, repaymentFrequency, interestPostingFrequency, firstInstallmentOn,
                agreedInstallment is {} amount ? LoanAmount(amount) : null, notes.Trim(), null, time.GetUtcNow());
            loan.Validate();
            return store.AddLoan(loan, Audit(actor.Username, "Disbursed loan recorded", JsonSerializer.Serialize(loan)));
        }
    }
    public IReadOnlyList<LoanListItem> SearchLoans(Guid session, string search = "")
    {
        lock (gate)
        {
            Authorize(session); search = search.Trim();
            var members = store.GetMembers().ToDictionary(m => m.Id);
            return store.GetLoans().Select(l => new LoanListItem(l, members[l.MemberId].MemberId, members[l.MemberId].FullName))
                .Where(l => l.Reference.Contains(search, StringComparison.OrdinalIgnoreCase) || l.MemberId.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || l.FullName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(l => l.DisbursedOn).ThenBy(l => l.Reference, StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }
    private static long LoanAmount(decimal amount)
    {
        if (amount <= 0 || amount > 1_000_000_000m || decimal.Round(amount, 2) != amount)
            throw new LedgerException("Enter a positive amount in rupees, at most 1,000,000,000, with no more than two decimal places.");
        return checked((long)(amount * 100m));
    }
}
