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
    public LoanLedgerWindow(LedgerApplication ledger, Guid session, LoanListItem row, DateOnly? asOf = null)
    {
        this.ledger = ledger; this.session = session; loan = row.Loan; InitializeComponent();
        LoanHeading.Text = $"{loan.Reference} · {row.MemberId} · {row.FullName}";
        LoanBalanceDate.SelectedDate = asOf?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today; Execute(Refresh);
    }
    private void Execute(Action action) { try { action(); } catch (Exception e) { LoanLedgerStatus.Text = e.Message; } }
    private void Refresh()
    {
        loan = ledger.SearchLoans(session).Single(l => l.Loan.Id == loan.Id).Loan;
        var enabled = loan.CalculationRulesVersion == MonthlyLoans.Policy;
        EnablePolicy.Visibility = !enabled && ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        PaymentButton.IsEnabled = InterestButton.IsEnabled = enabled;
        PolicyHint.Text = enabled
            ? "Daily closing principal, actual 365/366 days, monthly rounding to paisa. Unpaid interest does not earn interest. Enter receipts oldest first, before closing their month. Later receipts post earlier months automatically. Fees are disabled."
            : "An administrator must enable the approved monthly policy. It requires monthly repayment and interest posting, an agreed installment, and a first due date on the first of the month after disbursement. Yearly calculations are pending.";
        if (!enabled) { LoanTotals.Text = "No calculation policy enabled. Original principal is not a calculated current balance."; return; }
        var date = LedgerForm.Required(LoanBalanceDate); var balance = ledger.GetLoanBalances(session, loan.Id, date);
        LoanTotals.Text = $"Principal INR {balance.Principal:N2}    Posted unpaid interest INR {balance.PostedInterest:N2}    Overdue installments INR {balance.Overdue:N2}\nBalances exclude unposted interest. Overdue installments are part of the debt, not an extra charge.";
        LoanInstallments.ItemsSource = balance.Installments;
        var history = ledger.GetLoanHistory(session, loan.Id); LoanTransactions.ItemsSource = history.Where(e => e.Date <= date).Reverse().ToArray();
        var last = history.LastOrDefault(e => e.Kind == LoanEntryKind.Interest);
        LoanLedgerStatus.Text = last is null ? "No interest posted yet. Record historical receipts in date order before closing months."
            : $"Interest closed through {last.Date:dd MMM yyyy}. Receipts for that date or earlier require a correction workflow, which is not available yet.";
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(Refresh);
    private void Enable_Click(object sender, RoutedEventArgs e) => Execute(() => { ledger.EnableMonthlyLoan(session, loan.Id); Refresh(); });
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        TextBox amount = null!, reference = null!; DatePicker date = null!; var request = Guid.NewGuid(); LoanEntry? receipt = null;
        var form = new LedgerForm(this, "Loan payment", "Save loan payment", () => receipt = ledger.RecordLoanPayment(session, request, loan.Id,
            LedgerForm.Required(date), LedgerForm.Amount(amount), reference.Text));
        form.Hint("Pays oldest due installments, interest before principal. Any excess reduces principal after arrears are cleared. Future interest is not paid in advance.");
        date = form.Date("Receipt date", DateOnly.FromDateTime(DateTime.Today)); amount = form.Text("Payment INR"); reference = form.Text("Receipt reference");
        if (form.ShowDialog() == true) { Refresh(); LoanLedgerStatus.Text = $"Payment recorded. Interest INR {receipt!.Interest:N2}; principal INR {receipt.Principal:N2}, including extra principal INR {receipt.ExtraPrincipal:N2}."; }
    });
    private void Interest_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        DatePicker end = null!;
        var form = new LedgerForm(this, "Post loan interest", "Post interest", () => ledger.PostLoanInterest(session, loan.Id, LedgerForm.Required(end)));
        form.Hint("Enter all receipts through the selected month first. Posting closes that month and earlier months. Repeating a posting does not duplicate interest or installments.");
        end = form.Date("Close through month end", DateOnly.FromDateTime(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddDays(-1)));
        if (form.ShowDialog() == true) Refresh();
    });
}
