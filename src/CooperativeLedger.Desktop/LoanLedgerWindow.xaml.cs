using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class LoanLedgerWindow : Window
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private LoanRecord loan;
    public DateOnly BalanceDate => LedgerForm.Required(LoanBalanceDate);
    public DateOnly LastViewedDate { get; private set; }
    public LoanLedgerWindow(LedgerApplication ledger, Guid session, LoanListItem row, DateOnly? asOf = null)
    {
        this.ledger = ledger; this.session = session; loan = row.Loan; InitializeComponent();
        LoanHeading.Text = $"{loan.Reference} · {row.MemberId} · {row.FullName}";
        LastViewedDate = asOf ?? DateOnly.FromDateTime(DateTime.Today);
        LoanBalanceDate.SelectedDate = LastViewedDate.ToDateTime(TimeOnly.MinValue); Execute(Refresh);
    }
    private void Execute(Action action) { try { action(); } catch (Exception e) { LoanLedgerStatus.Text = e.Message; } }
    private void Refresh()
    {
        LoanLedgerStatus.Text = "";
        loan = ledger.SearchLoans(session).Single(l => l.Loan.Id == loan.Id).Loan;
        var enabled = loan.CalculationRulesVersion == MonthlyLoans.Policy;
        EnablePolicy.Visibility = !enabled && ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        EnablePolicy.IsEnabled = true;
        PaymentButton.IsEnabled = InterestButton.IsEnabled = enabled;
        PolicyHint.Text = enabled
            ? "Daily closing principal, actual 365/366 days, monthly rounding to paisa. Unpaid interest does not earn interest. Enter receipts oldest first, before closing their month. Later receipts post earlier months automatically. Fees are disabled."
            : "An administrator must enable the approved monthly policy. It requires monthly repayment and interest posting, an agreed installment, and a first due date on the first of the month after disbursement. Yearly calculations are pending.";
        if (!enabled)
        {
            try { MonthlyLoans.ValidateTerms(loan); }
            catch (LedgerException error) { EnablePolicy.IsEnabled = false; PolicyHint.Text = "Register-only loan. " + error.Message + " Saved terms cannot be edited. Ask the administrator to review the approved agreement; do not enter different terms to enable calculations."; }
            LoanTotals.Text = "No calculation policy enabled. Original principal is not a calculated current balance.";
            PostingNotice.Text = "Payments and interest posting are unavailable until a supported policy is enabled.";
            return;
        }
        var date = LedgerForm.Required(LoanBalanceDate); var balance = ledger.GetLoanBalances(session, loan.Id, date);
        LastViewedDate = date;
        LoanTotals.Text = $"As of {date:dd MMM yyyy}: principal INR {balance.Principal:N2}    Posted unpaid interest INR {balance.PostedInterest:N2}    Overdue installments INR {balance.Overdue:N2}\nBalances exclude unposted interest. Overdue installments are part of the debt, not an extra charge.";
        LoanInstallments.ItemsSource = balance.Installments;
        var history = ledger.GetLoanHistory(session, loan.Id); LoanTransactions.ItemsSource = history.Where(e => e.Date <= date).Reverse().ToArray();
        var last = history.LastOrDefault(e => e.Kind == LoanEntryKind.Interest);
        PostingNotice.Text = last is null ? "No interest posted yet. Record historical receipts in date order before closing months."
            : $"Interest closed through {last.Date:dd MMM yyyy}. Receipts for that date or earlier require a correction workflow, which is not available yet.";
        if (balance.Principal == 0 && balance.PostedInterest == 0)
            LoanLedgerStatus.Text = loan.AnnualRatePercent == 0 && date >= loan.DisbursedOn ? "Settled as of this balance date. This loan has a zero interest rate and no remaining debt."
                : "No posted debt at this balance date. Check for unposted interest before treating the loan as settled.";
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(Refresh);
    private void Enable_Click(object sender, RoutedEventArgs e) => Execute(() => { ledger.EnableMonthlyLoan(session, loan.Id); Refresh(); });
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        TextBox amount = null!, reference = null!; DatePicker date = null!; var request = Guid.NewGuid(); LoanEntry? receipt = null;
        var form = new LedgerForm(this, "Loan payment", "Save loan payment", () => receipt = ledger.RecordLoanPayment(session, request, loan.Id,
            LedgerForm.Required(date), LedgerForm.Amount(amount), reference.Text));
        form.Context(LoanHeading.Text);
        form.Hint(PostingNotice.Text);
        form.Hint("Pays oldest due installments, interest before principal. Any excess reduces principal after arrears are cleared. Earlier completed months are posted when you save. Future interest is not paid in advance. Check the receipt date and amount; corrections and reversals are not available.");
        date = form.Date("Receipt date", DateOnly.FromDateTime(DateTime.Today)); amount = form.Text("Payment INR"); reference = form.Text("Receipt reference");
        if (form.ShowDialog() == true)
        {
            if (LoanBalanceDate.SelectedDate < receipt!.Date.ToDateTime(TimeOnly.MinValue)) LoanBalanceDate.SelectedDate = receipt.Date.ToDateTime(TimeOnly.MinValue);
            Refresh(); LoanLedgerStatus.Text = $"Payment recorded: INR {receipt.Amount:N2} on {receipt.Date:dd MMM yyyy}. Interest INR {receipt.Interest:N2}; principal INR {receipt.Principal:N2}, including extra principal INR {receipt.ExtraPrincipal:N2}. Balances above include this receipt.";
        }
    });
    private void Interest_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        DatePicker end = null!;
        var form = new LedgerForm(this, "Post loan interest", "Post interest", () => ledger.PostLoanInterest(session, loan.Id, LedgerForm.Required(end)));
        form.Context(LoanHeading.Text);
        form.Hint(PostingNotice.Text);
        form.Hint("Enter all receipts through the selected month first. Posting closes that month and earlier months. You cannot enter receipts into a closed month, and reopening or reversing it is not available. Repeating a posting does not duplicate interest or installments.");
        end = form.Date("Close through month end", DateOnly.FromDateTime(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddDays(-1)));
        if (form.ShowDialog() == true)
        {
            var postedThrough = LedgerForm.Required(end);
            if (LoanBalanceDate.SelectedDate < postedThrough.ToDateTime(TimeOnly.MinValue)) LoanBalanceDate.SelectedDate = postedThrough.ToDateTime(TimeOnly.MinValue);
            Refresh(); LoanLedgerStatus.Text = $"Interest posted through {postedThrough:dd MMM yyyy}. Balances above include this posting. The next installment appears from its due date.";
        }
    });
}
