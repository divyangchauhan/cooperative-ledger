using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed partial class LedgerApplication
{
    private LoanRecord CalculatedLoan(Guid id)
    {
        var loan = store.GetLoans().SingleOrDefault(l => l.Id == id) ?? throw new LedgerException("Select an existing loan.");
        if (loan.CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException("Enable the approved monthly policy for this loan first.");
        return loan;
    }
    public void EnableMonthlyLoan(Guid session, Guid loanId)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true);
            var loan = store.GetLoans().SingleOrDefault(l => l.Id == loanId) ?? throw new LedgerException("Select an existing loan.");
            MonthlyLoans.ValidateTerms(loan);
            store.EnableLoanCalculations(loanId, Audit(actor.Username, "Loan calculation policy enabled", $"{loanId}: {MonthlyLoans.Policy}"));
        }
    }
    public IReadOnlyList<LoanEntry> GetLoanHistory(Guid session, Guid loanId)
    { lock (gate) { Authorize(session); return store.GetLoanEntries(loanId); } }
    public LoanBalances GetLoanBalances(Guid session, Guid loanId, DateOnly asOf)
    {
        lock (gate) { Authorize(session); var loan = CalculatedLoan(loanId); return new MonthlyLoans(loan, store.GetLoanEntries(loanId)).Balances(asOf); }
    }
    public void PostLoanInterest(Guid session, Guid loanId, DateOnly through)
    {
        lock (gate)
        {
            var actor = Authorize(session); var loan = CalculatedLoan(loanId);
            if (through >= DateOnly.FromDateTime(time.GetLocalNow().DateTime)) throw new LedgerException("Only close a completed month, after entering all its receipts.");
            var existing = store.GetLoanEntries(loanId);
            var additions = new MonthlyLoans(loan, existing).PostThrough(through);
            store.AppendLoanEntries(loanId, existing.Count, additions, Audit(actor.Username, "Loan interest posted", JsonSerializer.Serialize(additions)));
        }
    }
    public LoanEntry RecordLoanPayment(Guid session, Guid request, Guid loanId, DateOnly date, decimal amount, string reference)
    {
        lock (gate)
        {
            var actor = Authorize(session); var loan = CalculatedLoan(loanId); var paise = LoanAmount(amount); reference = reference.Trim();
            if (date > DateOnly.FromDateTime(time.GetLocalNow().DateTime)) throw new LedgerException("A payment cannot be dated in the future.");
            var existing = store.GetLoanEntries(loanId); var retry = existing.SingleOrDefault(e => e.Id == request);
            if (retry is not null)
            {
                if (retry.Kind != LoanEntryKind.Payment || retry.Date != date || retry.AmountPaise != paise || retry.Reference != reference)
                    throw new LedgerException("This payment request was already used for different details.");
                return retry;
            }
            var additions = new MonthlyLoans(loan, existing).Receive(request, date, paise, reference);
            store.AppendLoanEntries(loanId, existing.Count, additions, Audit(actor.Username, "Loan payment recorded", JsonSerializer.Serialize(additions)));
            return additions.Last();
        }
    }
}
