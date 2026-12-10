using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class SavingsView : UserControl
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private bool ready;
    private bool changing;
    private bool admin;
    private MemberSavings? current;
    public SavingsView(LedgerApplication ledger, Guid session)
    {
        this.ledger = ledger; this.session = session; InitializeComponent();
        admin = ledger.CurrentAccount(session).Role == StaffRole.Administrator;
        EnrollSavingsButton.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
        SavingsDate.SelectedDate = DateTime.Today; ready = true;
        Loaded += (_, _) => Execute(LoadMembers);
    }
    private Member Selected() => SavingsMembers.SelectedItem as Member ?? throw new LedgerException("Select a member from the list.");
    private void LoadMembers()
    {
        var id = (SavingsMembers.SelectedItem as Member)?.Id; changing = true;
        var members = ledger.SearchMembers(session, SavingsSearch.Text); SavingsMembers.ItemsSource = members;
        SavingsMembers.SelectedItem = members.FirstOrDefault(m => m.Id == id) ?? members.FirstOrDefault(); changing = false; Refresh();
    }
    public void ShowMember(Guid memberId, DateOnly asOf)
    {
        changing = true; SavingsSearch.Clear(); var members = ledger.SearchMembers(session); SavingsMembers.ItemsSource = members;
        SavingsMembers.SelectedItem = members.Single(m => m.Id == memberId); SavingsDate.SelectedDate = asOf.ToDateTime(TimeOnly.MinValue); changing = false; Refresh();
    }
    private void Search_Changed(object sender, TextChangedEventArgs e) { if (ready && !changing) Execute(LoadMembers); }
    private void Member_Changed(object sender, SelectionChangedEventArgs e) { if (ready && !changing) Execute(Refresh); }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(() => { Refresh(); SavingsStatus.Text = "Savings refreshed."; });
    private void Refresh()
    {
        OpenSavingsButton.IsEnabled = DepositSavingsButton.IsEnabled = WithdrawSavingsButton.IsEnabled = EnrollSavingsButton.IsEnabled = false;
        SavingsTransactions.ItemsSource = SavingsContributions.ItemsSource = null; current = null;
        SavingsTotals.Text = SavingsPolicyText.Text = SavingsAllocationText.Text = "";
        if (SavingsMembers.SelectedItem is not Member member)
        { SavingsHeading.Text = "Select a member"; SavingsTotals.Text = ""; SavingsPolicyText.Text = "Find a member or add one in Members."; return; }
        SavingsHeading.Text = member.MemberId + " · " + member.FullName;
        current = ledger.GetMemberSavings(session, member.Id, LedgerForm.Required(SavingsDate));
        var live = ledger.GetMemberSavings(session, member.Id, DateOnly.FromDateTime(DateTime.Today));
        OpenSavingsButton.IsEnabled = live.Account is null;
        OpenSavingsButton.Visibility = live.Account is null ? Visibility.Visible : Visibility.Collapsed;
        DepositSavingsButton.Visibility = WithdrawSavingsButton.Visibility = live.Account is not null ? Visibility.Visible : Visibility.Collapsed;
        EnrollSavingsButton.Visibility = admin && live.Account is not null && live.Enrollment is null ? Visibility.Visible : Visibility.Collapsed;
        DepositSavingsButton.IsEnabled = WithdrawSavingsButton.IsEnabled = live.Account is not null;
        EnrollSavingsButton.IsEnabled = live.Account is not null && live.Enrollment is null;
        SavingsTotals.Text = current.Account is null ? "No savings account open as of this date."
            : $"Savings balance INR {current.Balance:N2} · pending contributions INR {current.Pending:N2}\nOverdue contributions INR {current.Overdue:N2} · prepaid future months INR {current.Prepaid:N2}";
        SavingsPolicyText.Text = current.Policy is {} policy
            ? $"Assigned policy: {policy.Name} · INR {policy.MonthlyAmount:N2} monthly, due by day {policy.DueDay}. Rate {policy.AnnualRatePercent}% per year. Interest not calculated or credited."
            : live.Account is null ? "Open an account to record deposits and withdrawals. Shared policies are available in Society savings policies."
            : "No savings policy assigned as of this date. Deposits are accepted without a monthly obligation. An administrator can assign an available society policy.";
        SavingsTransactions.ItemsSource = current.Transactions.Reverse().ToArray(); SavingsContributions.ItemsSource = current.Contributions;
        SavingsAllocationText.Text = "Select a deposit to see the months it paid.";
    }
    private void Open_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); DatePicker date = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Open savings account", "Open account", () => ledger.OpenSavingsAccount(session, member.Id, LedgerForm.Required(date)));
        form.Context(member.MemberId + " · " + member.FullName); form.Hint("Opening creates an empty account. Record actual deposits separately; no membership fees or loans are transferred.");
        date = form.Date("Account opening date", DateOnly.FromDateTime(DateTime.Today));
        if (form.ShowDialog() == true) { SavingsDate.SelectedDate = DateTime.Today; Refresh(); SavingsStatus.Text = "Savings account opened. Record a deposit or assign an available savings policy."; }
    });
    private void Policies_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        new SavingsPoliciesWindow(ledger, session) { Owner = Window.GetWindow(this) }.ShowDialog();
        Refresh();
    });
    private void Enroll_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); var live = ledger.GetMemberSavings(session, member.Id, DateOnly.FromDateTime(DateTime.Today));
        if (live.Account is null) throw new LedgerException("Open a savings account first.");
        var policies = ledger.GetSavingsPolicies(session);
        var choices = policies.GroupBy(p => p.SchemeId).Select(g => g.OrderByDescending(p => p.EffectiveMonth).First()).OrderBy(p => p.Name).ToArray();
        if (choices.Length == 0) throw new LedgerException("Create a shared policy in Society savings policies first, then assign it to this member.");
        ComboBox scheme = null!; DatePicker first = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Assign savings policy", "Assign policy", () =>
        {
            if (scheme.SelectedItem is not SavingsPolicy chosen) throw new LedgerException("Choose an available savings policy.");
            ledger.EnrollSavings(session, live.Account.Id, chosen.SchemeId, LedgerForm.Required(first));
        });
        form.Context(member.MemberId + " · " + member.FullName);
        form.Hint("Choose an existing society policy and the first full contribution month. The member uses the shared policy's dated terms, not a separate copy. Existing deposits are not reallocated. Changing an existing assignment is not available yet.");
        scheme = form.Selection("Available savings policies", choices, nameof(SavingsPolicy.Name)); scheme.SelectedIndex = -1;
        first = form.Date("First contribution month, choose day 1", null);
        form.Summary(() =>
        {
            if (scheme.SelectedItem is not SavingsPolicy chosen) return "Select an available policy. No assignment has been saved.";
            DateOnly? start;
            try { start = DateInput.Optional(first); } catch (LedgerException) { return "Choose a valid first contribution month."; }
            if (start is null || start.Value.Day != 1) return "Choose day 1 of the first contribution month to see its terms.";
            var applicable = policies.Where(p => p.SchemeId == chosen.SchemeId && p.EffectiveMonth <= start).MaxBy(p => p.EffectiveMonth);
            return applicable is null ? "This policy has no version covering that first month. Choose a later month or another policy."
                : $"Starting {start:MMM yyyy}: INR {applicable.MonthlyAmount:N2} monthly, due by day {applicable.DueDay}, {applicable.AnnualRatePercent}% annual rate. Later dated policy versions apply to all assigned members. Interest is not calculated yet.";
        });
        if (form.ShowDialog() == true) { Refresh(); SavingsStatus.Text = "Savings policy assigned. Deposits pay oldest pending contributions first, then future months."; }
    });
    private void Deposit_Click(object sender, RoutedEventArgs e) => Execute(() => TransactionForm(SavingsTransactionKind.Deposit));
    private void Withdrawal_Click(object sender, RoutedEventArgs e) => Execute(() => TransactionForm(SavingsTransactionKind.Withdrawal));
    private void TransactionForm(SavingsTransactionKind kind)
    {
        var member = Selected(); var live = ledger.GetMemberSavings(session, member.Id, DateOnly.FromDateTime(DateTime.Today));
        if (live.Account is null) throw new LedgerException("Open a savings account first.");
        var request = Guid.NewGuid(); TextBox amount = null!, reference = null!; DatePicker date = null!;
        var form = new LedgerForm(Window.GetWindow(this), kind == SavingsTransactionKind.Deposit ? "Savings deposit" : "Savings withdrawal", "Save " + kind.ToString().ToLowerInvariant(), () =>
            ledger.RecordSavingsTransaction(session, request, live.Account.Id, LedgerForm.Required(date), kind, LedgerForm.Amount(amount), reference.Text));
        form.Context($"{member.MemberId} · {member.FullName}\nAvailable balance today INR {live.Balance:N2}");
        form.Hint(kind == SavingsTransactionKind.Deposit ? "Deposits increase savings. If enrolled, they pay oldest unpaid contributions first, then prepay future months."
            : "Withdrawals reduce savings without reopening fulfilled contributions. You cannot withdraw more than the available balance.");
        date = form.Date("Transaction date", DateOnly.FromDateTime(DateTime.Today)); amount = form.Text("Amount INR"); reference = form.Text("Receipt reference");
        form.Hint("Enter transactions in date order using their actual dates. Corrections and reversals are not available yet.");
        if (form.ShowDialog() == true) { SavingsDate.SelectedDate = DateTime.Today; Refresh(); SavingsStatus.Text = $"{kind} recorded. Savings and contribution balances updated."; }
    }
    private void Transaction_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (SavingsAllocationText is null) return;
        SavingsAllocationText.Text = SavingsTransactions.SelectedItem is SavingsTransaction entry
            ? $"{entry.Kind} INR {entry.Amount:N2} on {entry.Date:dd MMM yyyy}. " + (entry.Allocations.Count == 0 ? "No contribution allocation. Withdrawals do not reopen contributions."
                : string.Join(" · ", entry.Allocations.Select(a => $"{a.Month:MMM yyyy}: INR {a.AmountPaise / 100m:N2}"))) : "Select a deposit to see the months it paid.";
        if (SavingsTransactions.SelectedItem is not null) Dispatcher.BeginInvoke(() => SavingsAllocationText.BringIntoView());
    }
    private void Execute(Action action)
    {
        try { action(); SavingsStatus.Foreground = (System.Windows.Media.Brush)FindResource("Ink"); }
        catch (Exception error) { SavingsStatus.Text = error.Message; SavingsStatus.Foreground = System.Windows.Media.Brushes.Firebrick; }
    }
}
