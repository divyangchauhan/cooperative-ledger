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
        var loans = ledger.SearchLoans(session, LoanSearch.Text); LoansGrid.ItemsSource = loans;
        LoanStatus.Text = $"{loans.Count} loan records. Original principal is the amount disbursed, not the current balance.";
    }
    private void Search_Click(object sender, RoutedEventArgs e) => Execute(Refresh);
    private void Search_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; Execute(Refresh); } }
    private void Record_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = (LoanMemberChoice.SelectedItem as MemberOption)?.Member ?? throw new LedgerException("Create or select a member first.");
        var request = Guid.NewGuid();
        TextBox reference = null!, principal = null!, rate = null!, installment = null!, notes = null!;
        DatePicker approved = null!, disbursed = null!, first = null!;
        ComboBox repayment = null!, posting = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Record disbursed loan", "Save loan", () =>
            ledger.RecordLoan(session, request, member.Id, reference.Text, LedgerForm.Amount(principal), Rate(rate),
                LedgerForm.Required(approved), LedgerForm.Required(disbursed), (LoanFrequency)repayment.SelectedItem,
                (LoanFrequency)posting.SelectedItem, first.SelectedDate is {} date ? DateOnly.FromDateTime(date) : null,
                string.IsNullOrWhiteSpace(installment.Text) ? null : LedgerForm.Amount(installment), notes.Text));
        form.Hint($"Member {member.MemberId} · {member.FullName}\nCopy the approved terms. Saved terms cannot be edited in this increment.");
        reference = form.Text("Loan reference"); reference.MaxLength = 80;
        principal = form.Text("Original principal INR"); rate = form.Text("Approved annual rate %");
        approved = form.Date("Approval date", DateOnly.FromDateTime(DateTime.Today));
        disbursed = form.Date("Disbursement date", DateOnly.FromDateTime(DateTime.Today));
        repayment = form.Choice("Repayment frequency", LoanFrequency.Monthly);
        posting = form.Choice("Interest posting frequency", LoanFrequency.Monthly);
        form.Hint("Monthly calculations require both fields, with the first due date on the first of the month after disbursement. Otherwise leave both empty for a register-only record.");
        first = form.Date("First installment date", null); installment = form.Text("Agreed installment INR");
        notes = form.Text("Notes"); notes.MaxLength = 2000;
        if (form.ShowDialog() == true) { LoanSearch.Clear(); Refresh(); LoanStatus.Text = "Loan recorded. An administrator can enable the monthly calculation policy in Open loan ledger."; }
    });
    private static decimal Rate(TextBox field) => decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.GetCultureInfo("en-IN"), out var rate)
        ? rate : throw new LedgerException("Enter a valid annual rate percentage.");
    private void Details_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var row = LoansGrid.SelectedItem as LoanListItem ?? throw new LedgerException("Select a loan to view.");
        var loan = row.Loan;
        var details = $"Reference: {loan.Reference}\nMember: {row.MemberId} · {row.FullName}\n\nOriginal principal: INR {loan.OriginalPrincipal:N2}\nApproved annual rate: {loan.AnnualRatePercent}%\nApproval: {loan.ApprovedOn:dd MMM yyyy}\nDisbursement: {loan.DisbursedOn:dd MMM yyyy}\nRepayment: {loan.RepaymentFrequency}\nInterest posting: {loan.InterestPostingFrequency}\n";
        details += loan.FirstInstallmentOn is {} first ? $"First installment: {first:dd MMM yyyy}\nAgreed installment: INR {loan.AgreedInstallment:N2}\n" : "Agreed installment: not recorded\n";
        details += $"\nCalculation rules: {loan.CalculationStatus}\nOpen the loan ledger for posted records and balances.\n\nNotes: {loan.Notes}";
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
        new LoanLedgerWindow(ledger, session, row) { Owner = Window.GetWindow(this) }.ShowDialog(); Refresh();
    });
}
