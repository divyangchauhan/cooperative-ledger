using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class MemberDetailsWindow : Window
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private readonly Guid memberId;
    public bool OpenDuesRequested { get; private set; }
    public bool OpenSavingsRequested { get; private set; }
    public DuesHistoryRow? SelectedDuesPeriod { get; private set; }
    public DateOnly BalanceDate => LedgerForm.Required(DetailsDate);
    public DateOnly LastViewedDate { get; private set; }
    public MemberDetailsWindow(LedgerApplication ledger, Guid session, Guid memberId, DateOnly? asOf = null)
    {
        this.ledger = ledger; this.session = session; this.memberId = memberId; InitializeComponent();
        LastViewedDate = asOf ?? DateOnly.FromDateTime(DateTime.Today);
        DetailsDate.SelectedDate = LastViewedDate.ToDateTime(TimeOnly.MinValue); Refresh();
    }
    private void Refresh()
    {
        try
        {
            var details = ledger.GetMemberDetails(session, memberId, BalanceDate); var member = details.Member;
            LastViewedDate = BalanceDate;
            DetailsHeading.Text = member.FullName;
            DetailsIdentifier.Text = $"Member ID {member.MemberId}";
            DetailsMembership.Text = $"Joined {member.JoiningDate:dd MMM yyyy}. Membership {member.Terms.StartDate:dd MMM yyyy} to {(member.Terms.EndDate is {} end ? end.ToString("dd MMM yyyy") : "no end date")}. {member.Terms.Frequency}, {member.Terms.Basis} billing.";
            var totals = details.DuesSummary;
            DetailsDuesSummary.Text = $"Membership dues: assessed INR {totals.Assessed:N2} · paid INR {totals.Paid:N2} · outstanding INR {totals.Outstanding:N2} · overdue INR {totals.Overdue:N2}\n{totals.PendingCount} unpaid posted periods, {totals.OverdueCount} overdue.";
            DetailsUnposted.Text = $"{totals.UnpostedCount} unposted periods; {totals.MissingFeeCount} need a fee policy. Unposted charges are estimates and are excluded from balances.";
            var selectedPeriod = (MemberDuesGrid.SelectedItem as DuesHistoryRow)?.BillingPeriod.Start;
            MemberDuesGrid.ItemsSource = details.Dues.Reverse().ToArray();
            MemberDuesGrid.SelectedItem = MemberDuesGrid.Items.Cast<DuesHistoryRow>().FirstOrDefault(r => r.BillingPeriod.Start == selectedPeriod);
            var selectedId = (MemberLoansGrid.SelectedItem as MemberLoanDetails)?.Item.Loan.Id;
            MemberLoansGrid.ItemsSource = details.Loans;
            MemberLoansGrid.SelectedItem = details.Loans.FirstOrDefault(l => l.Item.Loan.Id == selectedId) ?? details.Loans.FirstOrDefault();
            var calculated = details.Loans.Where(l => l.Balances is not null).ToArray();
            DetailsLoanSummary.Text = details.Loans.Count == 0 ? "No loans recorded for this member as of this date."
                : calculated.Length == 0 ? $"{details.Loans.Count} loans. Balances are not calculated until their calculation policy is enabled."
                : $"{details.Loans.Count} loans. Calculated balances: principal INR {calculated.Sum(l => l.Principal):N2} · posted interest INR {calculated.Sum(l => l.PostedInterest):N2} · overdue INR {calculated.Sum(l => l.Overdue):N2}. {details.Loans.Count - calculated.Length} loans not calculated.";
            MemberLoansHint.Text = details.Loans.Count == 0 ? "No loans recorded for this member as of this date." : "Posted balances only. Overdue installments are included in principal and interest; do not add them again. Unposted interest is excluded. Blank balances mean calculations are not enabled.";
            var savings = details.Savings;
            MemberSavingsGrid.ItemsSource = savings.Transactions.Reverse().ToArray();
            MemberSavingsSummary.Text = savings.Account is null ? "No savings account open as of this date. Open the savings ledger to create one."
                : $"Savings balance INR {savings.Balance:N2} · pending contributions INR {savings.Pending:N2} · overdue INR {savings.Overdue:N2}\nPrepaid future months INR {savings.Prepaid:N2}. Interest not calculated or credited. Savings are separate from membership fees and loans.";
            DetailsStatus.Text = "Open dues, a loan or savings to continue working with this member.";
        }
        catch (Exception e)
        {
            MemberDuesGrid.ItemsSource = MemberLoansGrid.ItemsSource = null;
            MemberSavingsGrid.ItemsSource = null; MemberSavingsSummary.Text = "";
            DetailsDuesSummary.Text = DetailsLoanSummary.Text = DetailsUnposted.Text = ""; DetailsStatus.Text = e.Message;
        }
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();
    private void Savings_Click(object sender, RoutedEventArgs e)
    {
        try { _ = BalanceDate; OpenSavingsRequested = true; DialogResult = true; }
        catch (LedgerException error) { DetailsStatus.Text = error.Message; }
    }
    private void Dues_Click(object sender, RoutedEventArgs e)
    {
        SelectedDuesPeriod = MemberDuesGrid.SelectedItem as DuesHistoryRow;
        if (SelectedDuesPeriod?.Issue == UnpostedDuesIssue.OverlappingCharge) { DetailsStatus.Text = "Review the overlapping membership dates before opening this period."; return; }
        try { _ = BalanceDate; OpenDuesRequested = true; DialogResult = true; }
        catch (LedgerException error) { DetailsStatus.Text = error.Message; }
    }
    private void Loan_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (MemberLoanTerms is null) return;
        OpenMemberLoan.IsEnabled = MemberLoansGrid.SelectedItem is MemberLoanDetails;
        if (MemberLoansGrid.SelectedItem is not MemberLoanDetails selected) { MemberLoanTerms.Text = ""; SelectedLoanReference.Text = "Select a loan above."; return; }
        var loan = selected.Item.Loan;
        SelectedLoanReference.Text = "Selected loan " + loan.Reference;
        MemberLoanTerms.Text = $"Approved {loan.ApprovedOn:dd MMM yyyy} · Disbursed {loan.DisbursedOn:dd MMM yyyy} · Repayment {loan.RepaymentFrequency} · Interest posting {loan.InterestPostingFrequency}\n"
            + (loan.FirstInstallmentOn is {} first ? $"First installment {first:dd MMM yyyy}, agreed INR {loan.AgreedInstallment:N2}. " : "Agreed installment not recorded. ")
            + $"Calculation rules: {(loan.CalculationRulesVersion == MonthlyLoans.Policy ? "Approved monthly policy" : loan.CalculationStatus)}.\n{loan.Notes}";
    }
    private void Loan_Click(object sender, RoutedEventArgs e) => OpenLoan();
    private void Loan_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(MemberLoansGrid, source) is DataGridRow { Item: MemberLoanDetails })
        { e.Handled = true; OpenLoan(); }
    }
    private void OpenLoan()
    {
        if (MemberLoansGrid.SelectedItem is not MemberLoanDetails selected) return;
        try
        {
            var window = new LoanLedgerWindow(ledger, session, selected.Item, BalanceDate) { Owner = this };
            window.ShowDialog(); DetailsDate.SelectedDate = window.LastViewedDate.ToDateTime(TimeOnly.MinValue); Refresh();
        }
        catch (LedgerException error) { DetailsStatus.Text = error.Message; }
    }
}
