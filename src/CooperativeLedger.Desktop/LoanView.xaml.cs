using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class LoanView : UserControl
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private readonly Dictionary<Guid, DateOnly> balanceDates = [];
    private sealed record MemberOption(Member Member) { public string Label => $"{Member.MemberId} · {Member.FullName}"; }
    public LoanView(LedgerApplication ledger, Guid session)
    {
        this.ledger = ledger; this.session = session; InitializeComponent();
        RegisterDate.SelectedDate = DateTime.Today;
        Loaded += (_, _) => Execute(Refresh);
    }
    private void Execute(Action action) { try { action(); } catch (Exception e) { LoanStatus.Text = e.Message; } }
    private void Refresh()
    {
        if (!IsInitialized) return;
        if (RegisterDate.SelectedDate is null) { LoansGrid.ItemsSource = null; LoanCount.Text = ""; LoanStatus.Text = "Choose a valid balance date to see the register."; return; }
        var date = LedgerForm.Required(RegisterDate);
        var selected = (LoansGrid.SelectedItem as LoanRegisterRow)?.Loan.Id;
        var all = ledger.SearchLoans(session, LoanSearch.Text).Select(item => new LoanRegisterRow(item,
            item.Loan.CalculationRulesVersion == MonthlyLoans.Policy ? ledger.GetLoanBalances(session, item.Loan.Id, date) : null)).ToArray();
        var rows = all.Where(row => LoanFilter.SelectedIndex switch
        {
            1 => row.Balance?.Overdue > 0, 2 => row.NeedsSetup, 3 => row.NoPostedDebt, _ => true
        }).ToArray();
        LoansGrid.ItemsSource = rows;
        LoansGrid.SelectedItem = rows.FirstOrDefault(row => row.Loan.Id == selected);
        LoanCount.Text = $"{rows.Length} recorded disbursements";
        EmptyLoans.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyLoans.Text = ledger.SearchLoans(session).Count == 0
            ? ledger.SearchMembers(session).Count == 0 ? "No loans yet. Add a member in Members, then choose Record disbursed loan."
                : "No loans yet. Choose Record disbursed loan to enter an approved disbursement."
            : "No loans match this view. Clear Find loan or change Show to All loans.";
        LoanStatus.Text = "";
    }
    private void Search_Changed(object sender, TextChangedEventArgs e) { if (IsLoaded) Execute(Refresh); }
    private void Filter_Changed(object sender, RoutedEventArgs e) { if (IsLoaded) Execute(Refresh); }
    private void Search_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Execute(Refresh); } }
    private void Record_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var members = ledger.SearchMembers(session).Select(m => new MemberOption(m)).ToArray();
        if (members.Length == 0) throw new LedgerException("Create a member in Members before recording a loan.");
        ComboBox memberChoice = null!;
        var request = Guid.NewGuid();
        LoanRecord? saved = null;
        TextBox reference = null!, principal = null!, rate = null!, installment = null!, notes = null!;
        DatePicker approved = null!, disbursed = null!, first = null!;
        ComboBox repayment = null!, posting = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Record disbursed loan", "Save loan", () =>
            saved = ledger.RecordLoan(session, request, ((MemberOption)memberChoice.SelectedItem).Member.Id, reference.Text, LedgerForm.Amount(principal), Rate(rate),
                LedgerForm.Required(approved), LedgerForm.Required(disbursed), (LoanFrequency)repayment.SelectedItem,
                (LoanFrequency)posting.SelectedItem, first.SelectedDate is {} date ? DateOnly.FromDateTime(date) : null,
                string.IsNullOrWhiteSpace(installment.Text) ? null : LedgerForm.Amount(installment), notes.Text));
        form.UseLoanLayout("Record disbursed loan");
        form.Context("Copy the approved terms of money already disbursed by the society.");
        memberChoice = form.Selection("Member for new loan", members, "Label");
        form.Hint("Copy the approved terms. Saved terms cannot be edited.");
        reference = form.Text("Loan reference"); reference.MaxLength = 80;
        principal = form.Text("Original principal INR"); rate = form.Text("Approved annual rate %");
        approved = form.Date("Approval date", DateOnly.FromDateTime(DateTime.Today));
        disbursed = form.Date("Disbursement date", DateOnly.FromDateTime(DateTime.Today));
        repayment = form.Choice("Repayment frequency", LoanFrequency.Monthly);
        posting = form.Choice("Interest posting frequency", LoanFrequency.Monthly);
        form.Hint("Enter both installment fields if the agreement supplies them; otherwise leave both empty. Yearly terms can be recorded here. Calculations require monthly repayment and posting, with the first due date on the first of the next month.");
        first = form.Date("First installment date", null); installment = form.Text("Agreed installment INR");
        notes = form.Text("Notes"); notes.MaxLength = 2000;
        form.Pair(reference, principal); form.Pair(rate, repayment); form.Pair(approved, disbursed); form.Pair(first, installment);
        form.Summary(() => $"Loan {reference.Text} for {((MemberOption)memberChoice.SelectedItem).Member.MemberId}. Principal INR {principal.Text}; annual rate {rate.Text}%.\nApproved {DateInput.Review(approved)}; disbursed {DateInput.Review(disbursed)}. {repayment.SelectedItem} repayment; {posting.SelectedItem} interest posting.\nFirst installment {DateInput.Review(first)}, agreed INR {(string.IsNullOrWhiteSpace(installment.Text) ? "not recorded" : installment.Text)}. Saved terms cannot be edited.");
        if (form.ShowDialog() == true)
        {
            LoanSearch.Clear(); LoanFilter.SelectedIndex = 0; Refresh();
            OpenLoan(ledger.SearchLoans(session).Single(l => l.Loan.Id == saved!.Id));
            LoanStatus.Text = "Loan recorded. Review the terms and policy eligibility below.";
        }
    });
    private static decimal Rate(TextBox field) => decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("en-IN"), out var rate)
        ? rate : throw new LedgerException("Enter a valid annual rate percentage.");
    private void OpenLoan(LoanListItem row)
    {
        var detail = new LoanDetailView(ledger, session, row, balanceDates.GetValueOrDefault(row.Loan.Id, LedgerForm.Required(RegisterDate)));
        detail.EntryRecorded += () => LoanStatus.Text = "";
        DetailHost.Content = detail; RegisterPanel.Visibility = Visibility.Collapsed; DetailPanel.Visibility = Visibility.Visible;
        LoanStatus.Text = "";
    }
    private void Open_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (sender is FrameworkElement { DataContext: LoanRegisterRow row }) OpenLoan(row.Item);
    });
    private void Back_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (DetailHost.Content is LoanDetailView detail) balanceDates[detail.LoanId] = detail.LastViewedDate;
        DetailHost.Content = null; DetailPanel.Visibility = Visibility.Collapsed; RegisterPanel.Visibility = Visibility.Visible;
        Refresh(); LoanSearch.Focus();
    });
    private void Loan_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Home && LoansGrid.SelectedItem is null && LoansGrid.Items.Count > 0)
        { LoansGrid.SelectedIndex = 0; LoansGrid.ScrollIntoView(LoansGrid.SelectedItem); e.Handled = true; }
        if (e.Key == Key.Enter && LoansGrid.SelectedItem is LoanRegisterRow row) { e.Handled = true; Execute(() => OpenLoan(row.Item)); }
    }
    private void Loan_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(LoansGrid, source) is DataGridRow { Item: LoanRegisterRow row })
        { e.Handled = true; Execute(() => OpenLoan(row.Item)); }
    }
}
