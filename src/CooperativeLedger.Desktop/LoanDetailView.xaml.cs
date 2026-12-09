using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class LoanDetailView : UserControl
{
    public event Action? EntryRecorded;
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private LoanRecord loan;
    public Guid LoanId => loan.Id;
    private readonly LoanListItem identity;
    public DateOnly BalanceDate => LedgerForm.Required(LoanBalanceDate);
    public DateOnly LastViewedDate { get; private set; }
    public LoanDetailView(LedgerApplication ledger, Guid session, LoanListItem row, DateOnly? asOf = null)
    {
        this.ledger = ledger; this.session = session; identity = row; loan = row.Loan; InitializeComponent();
        LoanHeading.Text = row.FullName;
        System.Windows.Automation.AutomationProperties.SetName(LoanHeading, $"{loan.Reference} · {row.MemberId} · {row.FullName}");
        LoanIdentity.Text = $"{loan.Reference} · Member {row.MemberId} · {loan.RepaymentFrequency} repayment";
        AddTerm("Original principal", DuesDisplay.Money(loan.OriginalPrincipal));
        AddTerm("Fixed annual rate", $"{loan.AnnualRatePercent}%");
        AddTerm("Approved", loan.ApprovedOn.ToString("d MMM yyyy")); AddTerm("Disbursed", loan.DisbursedOn.ToString("d MMM yyyy"));
        AddTerm("Repayment", loan.RepaymentFrequency.ToString()); AddTerm("Interest posting", loan.InterestPostingFrequency.ToString());
        AddTerm("First installment", loan.FirstInstallmentOn?.ToString("d MMM yyyy") ?? "Not recorded");
        AddTerm("Agreed installment", loan.AgreedInstallment is {} agreed ? DuesDisplay.Money(agreed) : "Not recorded");
        LoanNotes.Text = string.IsNullOrWhiteSpace(loan.Notes) ? "No notes recorded." : loan.Notes;
        LastViewedDate = asOf ?? DateOnly.FromDateTime(DateTime.Today);
        LoanBalanceDate.SelectedDate = LastViewedDate.ToDateTime(TimeOnly.MinValue); Execute(Refresh);
    }
    private void Execute(Action action) { try { action(); } catch (Exception e) { LoanLedgerStatus.Text = e.Message; } }
    private void AddTerm(string label, string value)
    {
        var panel = new StackPanel { Margin = new(0, 0, 12, 18) };
        panel.Children.Add(new TextBlock { Text = label, Style = (Style)FindResource("Caption"), Margin = new(0, 0, 0, 5) });
        panel.Children.Add(new TextBlock { Text = value }); LoanTerms.Children.Add(panel);
    }
    private void Refresh()
    {
        LoanLedgerStatus.Text = "";
        var date = LedgerForm.Required(LoanBalanceDate);
        loan = ledger.SearchLoans(session).Single(l => l.Loan.Id == loan.Id).Loan;
        var enabled = loan.CalculationRulesVersion == MonthlyLoans.Policy;
        EnablePolicy.Visibility = !enabled && ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        EnablePolicy.IsEnabled = true;
        PaymentButton.IsEnabled = InterestButton.IsEnabled = enabled;
        CalculatedPanel.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        PolicyNotice.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
        InstallmentsTab.Visibility = HistoryTab.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LoanBadge.Background = (System.Windows.Media.Brush)FindResource(enabled ? "Paper" : "WarningPaper");
        LastViewedDate = date;
        if (!enabled)
        {
            PolicyHint.Text = "Calculations are not enabled for this loan. An administrator can enable the approved monthly policy for eligible terms. Original principal is not a current balance.";
            try { MonthlyLoans.ValidateTerms(loan); }
            catch (LedgerException error) { EnablePolicy.IsEnabled = false; PolicyHint.Text = "Register-only loan. " + error.Message + " Saved terms cannot be edited. Ask the administrator to review the approved agreement."; }
            LoanBadgeText.Text = new LoanRegisterRow(identity, null).Status;
            TermsTab.IsSelected = true;
            return;
        }
        var balance = ledger.GetLoanBalances(session, loan.Id, date);
        LoanBadgeText.Text = new LoanRegisterRow(identity, balance).Status;
        PrincipalTotal.Text = DuesDisplay.Money(balance.Principal); InterestTotal.Text = DuesDisplay.Money(balance.PostedInterest); OverdueTotal.Text = DuesDisplay.Money(balance.Overdue);
        System.Windows.Automation.AutomationProperties.SetName(LoanTotals, $"As of {date:dd MMM yyyy}: principal INR {balance.Principal:N2}; posted unpaid interest INR {balance.PostedInterest:N2}; overdue installments INR {balance.Overdue:N2}. Unposted interest is excluded. Overdue is part of the existing debt.");
        LoanInstallments.ItemsSource = balance.Installments.OrderByDescending(i => i.DueDate).Select(i => new LoanInstallmentRow(i, date)).ToArray();
        NoInstallments.Visibility = balance.Installments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var history = ledger.GetLoanHistory(session, loan.Id);
        var visible = history.Where(e => e.Date <= date).Reverse().Select(e => new LoanActivity(e)).ToArray(); LoanTransactions.ItemsSource = visible;
        NoHistory.Visibility = visible.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        var last = history.LastOrDefault(e => e.Kind == LoanEntryKind.Interest);
        ClosedHeading.Text = last is null ? "No interest posted yet" : $"Interest closed through {last.Date:d MMM yyyy}";
        PostingNotice.Text = last is null ? "Record historical receipts in date order before closing months."
            : "Later interest is not posted. Enter all receipts before closing their month.";
        if (balance.Principal == 0 && balance.PostedInterest == 0)
        {
            PaymentButton.IsEnabled = false;
            LoanBadge.Background = (System.Windows.Media.Brush)FindResource("SelectionPaper");
            LoanLedgerStatus.Text = loan.AnnualRatePercent == 0 && date >= loan.DisbursedOn ? "Settled as of this balance date. This loan has a zero interest rate and no remaining debt."
                : "No posted debt at this balance date. Check for unposted interest before treating the loan as settled.";
        }
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(Refresh);
    private void Enable_Click(object sender, RoutedEventArgs e) => Execute(() => { ledger.EnableMonthlyLoan(session, loan.Id); Refresh(); InstallmentsTab.IsSelected = true; });
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        TextBox amount = null!, reference = null!; DatePicker date = null!; var request = Guid.NewGuid(); LoanEntry? receipt = null;
        var form = new LedgerForm(Window.GetWindow(this), "Loan payment", "Save loan payment", () => receipt = ledger.RecordLoanPayment(session, request, loan.Id,
            LedgerForm.Required(date), LedgerForm.Amount(amount), reference.Text));
        form.UseLoanLayout("Record loan payment");
        form.Context($"{identity.FullName} · {loan.Reference} · Member {identity.MemberId}");
        form.Notice($"Posted balances as of {LastViewedDate:d MMM yyyy}\nOverdue installments {OverdueTotal.Text}\nPrincipal {PrincipalTotal.Text} · Posted interest {InterestTotal.Text}");
        amount = form.Text("Payment INR"); date = form.Date("Receipt date", DateOnly.FromDateTime(DateTime.Today)); reference = form.Text("Receipt reference");
        form.Hint("Pays oldest due installments, interest before principal. Any excess reduces principal. Saving also posts earlier completed months.");
        form.Notice("Enter receipts in date order, before closing their month. Corrections and reversals are not available.", warning: true);
        form.Pair(amount, date);
        if (form.ShowDialog() == true)
        {
            if (LoanBalanceDate.SelectedDate < receipt!.Date.ToDateTime(TimeOnly.MinValue)) LoanBalanceDate.SelectedDate = receipt.Date.ToDateTime(TimeOnly.MinValue);
            Refresh(); LoanLedgerStatus.Text = $"Payment recorded: INR {receipt.Amount:N2} on {receipt.Date:dd MMM yyyy}. Interest INR {receipt.Interest:N2}; principal INR {receipt.Principal:N2}, including extra principal INR {receipt.ExtraPrincipal:N2}. Balances above include this receipt.";
            EntryRecorded?.Invoke();
        }
    });
    private void Interest_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        DatePicker end = null!; CheckBox receiptsReviewed = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Post loan interest", "Post interest", () =>
        {
            var through = LedgerForm.Required(end);
            if (receiptsReviewed.IsChecked != true) throw new LedgerException("Confirm that all receipts through the chosen month have been entered before closing it.");
            ledger.PostLoanInterest(session, loan.Id, through);
        });
        form.UseLoanLayout(form.Title);
        form.Context($"{identity.FullName} · {loan.Reference} · Member {identity.MemberId}");
        form.Hint(ClosedHeading.Text + ". " + PostingNotice.Text);
        form.Hint("Enter all receipts through the selected month first. Posting closes that month and earlier months. You cannot enter receipts into a closed month, and reopening or reversing it is not available. Repeating a posting does not duplicate interest or installments.");
        end = form.Date("Close through month end", null);
        receiptsReviewed = form.Confirmation("I have entered all receipts through the chosen month.");
        end.SelectedDateChanged += (_, _) => receiptsReviewed.IsChecked = false;
        if (form.ShowDialog() == true)
        {
            var postedThrough = LedgerForm.Required(end);
            if (LoanBalanceDate.SelectedDate < postedThrough.ToDateTime(TimeOnly.MinValue)) LoanBalanceDate.SelectedDate = postedThrough.ToDateTime(TimeOnly.MinValue);
            Refresh(); LoanLedgerStatus.Text = $"Interest posted through {postedThrough:dd MMM yyyy}. Balances above include this posting. The next installment appears from its due date.";
            EntryRecorded?.Invoke();
        }
    });
}
