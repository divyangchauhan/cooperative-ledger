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
        Loaded += (_, _) => Execute(() =>
        {
            var selected = (LoanMemberChoice.SelectedItem as MemberOption)?.Member.Id;
            var members = ledger.SearchMembers(session).Select(m => new MemberOption(m)).ToArray();
            LoanMemberChoice.ItemsSource = members;
            LoanMemberChoice.SelectedItem = members.FirstOrDefault(m => m.Member.Id == selected) ?? members.FirstOrDefault();
            Refresh();
        });
    }
    private void Execute(Action action) { try { action(); } catch (Exception e) { LoanStatus.Text = e.Message; } }
    private void Refresh()
    {
        var selected = (LoansGrid.SelectedItem as LoanListItem)?.Loan.Id;
        var loans = ledger.SearchLoans(session, LoanSearch.Text); LoansGrid.ItemsSource = loans;
        LoansGrid.SelectedItem = loans.FirstOrDefault(l => l.Loan.Id == selected);
        LoanStatus.Text = loans.Count == 0 ? "No matching loans. Clear the search to see all records. To record a disbursement, choose its member above. Create the member in Members first if needed."
            : $"{loans.Count} loan records. Original principal is not the current balance. Select a loan and press Enter to open its ledger.";
    }
    private void Search_Click(object sender, RoutedEventArgs e) => Execute(Refresh);
    private void Search_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Execute(Refresh); } }
    private void Record_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = (LoanMemberChoice.SelectedItem as MemberOption)?.Member ?? throw new LedgerException("Create or select a member first.");
        var request = Guid.NewGuid();
        LoanRecord? saved = null;
        TextBox reference = null!, principal = null!, rate = null!, installment = null!, notes = null!;
        DatePicker approved = null!, disbursed = null!, first = null!;
        ComboBox repayment = null!, posting = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Record disbursed loan", "Save loan", () =>
            saved = ledger.RecordLoan(session, request, member.Id, reference.Text, LedgerForm.Amount(principal), Rate(rate),
                LedgerForm.Required(approved), LedgerForm.Required(disbursed), (LoanFrequency)repayment.SelectedItem,
                (LoanFrequency)posting.SelectedItem, first.SelectedDate is {} date ? DateOnly.FromDateTime(date) : null,
                string.IsNullOrWhiteSpace(installment.Text) ? null : LedgerForm.Amount(installment), notes.Text));
        form.Context($"Member {member.MemberId} · {member.FullName}");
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
        form.Summary(() => $"Loan {reference.Text} for {member.MemberId}. Principal INR {principal.Text}; annual rate {rate.Text}%.\nApproved {DateInput.Review(approved)}; disbursed {DateInput.Review(disbursed)}. {repayment.SelectedItem} repayment; {posting.SelectedItem} interest posting.\nFirst installment {DateInput.Review(first)}, agreed INR {(string.IsNullOrWhiteSpace(installment.Text) ? "not recorded" : installment.Text)}. Saved terms cannot be edited.");
        if (form.ShowDialog() == true)
        {
            Refresh();
            if (!LoansGrid.Items.Cast<LoanListItem>().Any(l => l.Loan.Id == saved!.Id)) { LoanSearch.Clear(); Refresh(); }
            LoansGrid.SelectedItem = LoansGrid.Items.Cast<LoanListItem>().Single(l => l.Loan.Id == saved!.Id); LoansGrid.ScrollIntoView(LoansGrid.SelectedItem);
            LoanStatus.Text = "Loan recorded and selected. Open loan ledger to see policy eligibility, interest and payments.";
        }
    });
    private static decimal Rate(TextBox field) => decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("en-IN"), out var rate)
        ? rate : throw new LedgerException("Enter a valid annual rate percentage.");
    private void Details_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var row = LoansGrid.SelectedItem as LoanListItem ?? throw new LedgerException("Select a loan to view.");
        var loan = row.Loan;
        var details = $"Reference: {loan.Reference}\nMember: {row.MemberId} · {row.FullName}\n\nOriginal principal: INR {loan.OriginalPrincipal:N2}\nApproved annual rate: {loan.AnnualRatePercent}%\nApproval: {loan.ApprovedOn:dd MMM yyyy}\nDisbursement: {loan.DisbursedOn:dd MMM yyyy}\nRepayment: {loan.RepaymentFrequency}\nInterest posting: {loan.InterestPostingFrequency}\n";
        details += loan.FirstInstallmentOn is {} first ? $"First installment: {first:dd MMM yyyy}\nAgreed installment: INR {loan.AgreedInstallment:N2}\n" : "Agreed installment: not recorded\n";
        details += $"\nCalculation rules: {(loan.CalculationRulesVersion == MonthlyLoans.Policy ? "Approved monthly policy" : loan.CalculationStatus)}\nOpen the loan ledger for posted records and balances.\n\nNotes: {loan.Notes}";
        var window = new Window { Owner = Window.GetWindow(this), Title = "Loan details", Width = 560, Height = 600, MinWidth = 420, MinHeight = 350,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Style = (Style)FindResource(typeof(Window)) };
        var root = new DockPanel { Margin = new(24) }; var close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Left };
        DockPanel.SetDock(close, Dock.Bottom); root.Children.Add(close);
        root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new TextBlock { Text = details, TextWrapping = TextWrapping.Wrap } });
        window.Content = root; window.ShowDialog();
    });
    private void Ledger_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var row = LoansGrid.SelectedItem as LoanListItem ?? throw new LedgerException("Select a loan first.");
        var window = new LoanLedgerWindow(ledger, session, row, balanceDates.GetValueOrDefault(row.Loan.Id, DateOnly.FromDateTime(DateTime.Today))) { Owner = Window.GetWindow(this) };
        window.ShowDialog(); balanceDates[row.Loan.Id] = window.LastViewedDate; Refresh();
    });
    private void Loan_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Home && LoansGrid.SelectedItem is null && LoansGrid.Items.Count > 0)
        { LoansGrid.SelectedIndex = 0; LoansGrid.ScrollIntoView(LoansGrid.SelectedItem); e.Handled = true; }
        if (e.Key == Key.Enter) { e.Handled = true; Ledger_Click(sender, e); }
    }
    private void Loan_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(LoansGrid, source) is DataGridRow { Item: LoanListItem })
        { e.Handled = true; Ledger_Click(sender, e); }
    }
}
