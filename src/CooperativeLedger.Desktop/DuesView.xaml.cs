using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class DuesView : UserControl
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private sealed record MemberOption(Member Member) { public string Label => $"{Member.MemberId} · {Member.FullName}"; }
    public DuesView(LedgerApplication ledger, Guid session)
    {
        this.ledger = ledger; this.session = session; InitializeComponent();
        PeriodDate.SelectedDate = BalanceDate.SelectedDate = DateTime.Today;
        FeeButton.Visibility = ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        Loaded += (_, _) => Execute(Refresh);
    }
    private Member Selected() => (MemberChoice.SelectedItem as MemberOption)?.Member ?? throw new LedgerException("Choose a member.");
    public void ShowMember(Guid memberId, DateOnly asOf, DuesHistoryRow? row = null) => Execute(() =>
    {
        BalanceDate.SelectedDate = asOf.ToDateTime(TimeOnly.MinValue); Refresh();
        MemberChoice.SelectedItem = MemberChoice.Items.Cast<MemberOption>().Single(o => o.Member.Id == memberId);
        var member = Selected();
        var date = row?.BillingPeriod.Start ?? asOf;
        if (row?.Posted is null && date < member.Terms.StartDate) date = member.Terms.StartDate;
        PeriodDate.SelectedDate = date.ToDateTime(TimeOnly.MinValue); RefreshBalances();
        if (row?.Posted is {} posted)
        {
            DuesGrid.SelectedItem = DuesGrid.Items.Cast<DuesBalance>().FirstOrDefault(b => b.Assessment.Id == posted.Assessment.Id);
            if (DuesGrid.SelectedItem is {} selected) DuesGrid.ScrollIntoView(selected);
        }
        DuesStatus.Text = "Member selected from details. Review the period before posting or recording a payment.";
    });
    private void Execute(Action action)
    {
        try { action(); }
        catch (Exception e) { DuesStatus.Text = e.Message; }
    }
    private void Refresh()
    {
        var selected = (MemberChoice.SelectedItem as MemberOption)?.Member.Id;
        var options = ledger.SearchMembers(session).Select(m => new MemberOption(m)).ToArray();
        MemberChoice.ItemsSource = options; MemberChoice.SelectedItem = options.FirstOrDefault(o => o.Member.Id == selected) ?? options.FirstOrDefault();
        var fees = ledger.GetFeePolicies(session);
        FeeSummary.Text = fees.Count == 0 ? "No fee policy yet. An administrator must set the monthly and yearly amounts before posting charges."
            : $"{fees.Count} fee {(fees.Count == 1 ? "policy" : "policies")}. Latest from {fees[^1].EffectiveFrom:dd MMM yyyy}: monthly INR {fees[^1].MonthlyAmount:N2}, yearly INR {fees[^1].YearlyAmount:N2}.\nCalculation uses the policy effective at the selected period start.";
        RefreshBalances();
        UpdateChargeAvailability();
    }
    private void UpdateChargeAvailability()
    {
        CalculateButton.IsEnabled = PostButton.IsEnabled = false;
        FeeNotice.Visibility = Visibility.Collapsed;
        if (MemberChoice.SelectedItem is not MemberOption option) return;
        try
        {
            var date = LedgerForm.Required(PeriodDate);
            var period = MembershipDues.PeriodContaining(option.Member.Terms, date);
            if (!ledger.GetFeePolicies(session).Any(f => f.EffectiveFrom <= period.Start))
            {
                var action = ledger.CurrentAccount(session).Role == StaffRole.Administrator
                    ? "Choose Add fee policy and enter the society's fees"
                    : "Sign in as administrator, then choose Add fee policy and enter the society's fees";
                FeeNotice.Text = $"No fee policy covers this period. {action} with an effective date on or before {period.Start:dd MMM yyyy}.";
                FeeNotice.Visibility = Visibility.Visible;
                return;
            }
            _ = ledger.PreviewDues(session, option.Member.Id, date);
            CalculateButton.IsEnabled = PostButton.IsEnabled = true;
        }
        catch (LedgerException error)
        {
            FeeNotice.Text = error.Message;
            FeeNotice.Visibility = Visibility.Visible;
        }
    }
    private void RefreshBalances()
    {
        var id = (MemberChoice.SelectedItem as MemberOption)?.Member.Id;
        DuesGrid.ItemsSource = ledger.GetDues(session, LedgerForm.Required(BalanceDate)).Where(b => b.Assessment.MemberId == id).ToArray();
    }
    private void Choice_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (TermsText is null) return;
        QuoteText.Text = "";
        QuoteText.Visibility = Visibility.Collapsed;
        if (MemberChoice.SelectedItem is MemberOption option)
        {
            var terms = option.Member.Terms;
            TermsText.Text = $"{terms.StartDate:dd MMM yyyy} to {(terms.EndDate is {} end ? end.ToString("dd MMM yyyy") : "no end date")}. {terms.Frequency}, {terms.Basis}. "
                + (terms.Basis == BillingBasis.Anniversary ? "Due on the period start date." : "Due on the configured calendar day.");
            if (BalanceDate.SelectedDate is not null) Execute(RefreshBalances);
        }
        UpdateChargeAvailability();
    }
    private void Period_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (QuoteText is null) return;
        QuoteText.Text = ""; QuoteText.Visibility = Visibility.Collapsed;
        UpdateChargeAvailability();
    }
    private void Calculate_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); var quote = ledger.PreviewDues(session, member.Id, LedgerForm.Required(PeriodDate));
        var due = MembershipDues.DueDate(member.Terms, quote.Period, quote.Policy);
        QuoteText.Text = $"{quote.Period.Start:dd MMM yyyy} to {quote.Period.End:dd MMM yyyy}: INR {quote.Amount:N2}. Due {due:dd MMM yyyy}. Active {quote.ActiveDays} of {quote.PeriodDays} days.";
        QuoteText.Visibility = Visibility.Visible;
        DuesStatus.Text = "Preview only. Choose Post charge to add it to the ledger. Existing posted charges remain unchanged.";
    });
    private void Post_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var charge = ledger.GenerateDues(session, Selected().Id, LedgerForm.Required(PeriodDate)); RefreshBalances();
        QuoteText.Visibility = Visibility.Collapsed;
        DuesStatus.Text = $"Charge recorded: INR {charge.Amount:N2}, due {charge.DueDate:dd MMM yyyy}. Repeating this action keeps the existing charge.";
    });
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(() => { Refresh(); DuesStatus.Text = "Balances refreshed."; });
    private void History_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected();
        var window = new DuesHistoryWindow(ledger, session, member, LedgerForm.Required(BalanceDate)) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() != true || window.SelectedPeriod is not {} row) return;
        var date = row.Posted is null && row.BillingPeriod.Start < member.Terms.StartDate ? member.Terms.StartDate : row.BillingPeriod.Start;
        PeriodDate.SelectedDate = date.ToDateTime(TimeOnly.MinValue);
        RefreshBalances();
        if (row.Posted is {} posted)
        {
            DuesGrid.SelectedItem = DuesGrid.Items.Cast<DuesBalance>().FirstOrDefault(b => b.Assessment.Id == posted.Assessment.Id);
            if (DuesGrid.SelectedItem is {} selected) DuesGrid.ScrollIntoView(selected);
            DuesStatus.Text = "Posted period selected. Choose Record payment to pay its remaining balance.";
        }
        else DuesStatus.Text = "Unposted period selected. Review Calculate charge, then choose Post charge to add it to the ledger.";
    });
    private void Membership_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); var terms = member.Terms;
        DatePicker start = null!, end = null!; ComboBox frequency = null!, basis = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Membership dates", "Save membership", () => ledger.SetMembership(session, member.Id,
            new(LedgerForm.Required(start), end.SelectedDate is {} last ? DateOnly.FromDateTime(last) : null,
                (MembershipFrequency)frequency.SelectedItem, (BillingBasis)basis.SelectedItem), member.Revision));
        form.Hint(member.MemberId + " · " + member.FullName + "\nBoth dates are inclusive. Leave the end date empty for ongoing membership. Posted charges stay unchanged.");
        start = form.Date("Membership start", terms.StartDate); end = form.Date("Membership end", terms.EndDate);
        frequency = form.Choice("Billing frequency", terms.Frequency); basis = form.Choice("Billing basis", terms.Basis);
        if (form.ShowDialog() == true) { Refresh(); DuesStatus.Text = "Membership dates saved."; }
    });
    private void Fees_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        DatePicker date = null!; TextBox monthly = null!, yearly = null!, day = null!; ComboBox mode = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Fee policy", "Save fee policy", () =>
        {
            if (!int.TryParse(day.Text, out var dueDay)) throw new LedgerException("Enter a calendar due day from 1 to 31.");
            ledger.AddFeePolicy(session, LedgerForm.Required(date), LedgerForm.Amount(monthly), LedgerForm.Amount(yearly), dueDay, (JoiningChargeMode)mode.SelectedItem);
        });
        form.Hint("Fees apply to periods starting on or after this date. Posted charges stay unchanged. Anniversary charges are always due at the period start. A calendar due day beyond the month's length uses its last day.");
        var effectiveFrom = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        if (MemberChoice.SelectedItem is MemberOption selected && PeriodDate.SelectedDate is { Year: >= 1900 and <= 9998 } selectedDate
            && (selected.Member.Terms.Basis == BillingBasis.Calendar || DateOnly.FromDateTime(selectedDate) >= selected.Member.Terms.StartDate))
            effectiveFrom = MembershipDues.PeriodContaining(selected.Member.Terms, DateOnly.FromDateTime(selectedDate)).Start;
        date = form.Date("Effective from", effectiveFrom);
        monthly = form.Text("Monthly fee in INR"); yearly = form.Text("Yearly fee in INR"); day = form.Text("Calendar due day", "1");
        mode = form.Choice("Partial-period fee", JoiningChargeMode.FullPeriod);
        form.Hint("FullPeriod charges the full fee. Prorated uses active calendar days, including the first and last active days, rounded to the nearest paisa.");
        if (form.ShowDialog() == true) { Refresh(); DuesStatus.Text = "Fee policy saved."; }
    });
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (DuesGrid.SelectedItem is not DuesBalance selected) throw new LedgerException("Select a posted charge to record its payment.");
        var request = Guid.NewGuid(); TextBox amount = null!, reference = null!; DatePicker date = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Dues payment", "Save payment", () =>
            ledger.RecordDuesPayment(session, request, selected.Assessment.Id, LedgerForm.Required(date), LedgerForm.Amount(amount), reference.Text));
        form.Hint($"{selected.MemberId} · {selected.FullName}\n{selected.Period}\nOutstanding at the displayed balance date: INR {selected.Outstanding:N2}.");
        amount = form.Text("Payment in INR", selected.Outstanding.ToString("0.00", CultureInfo.GetCultureInfo("en-IN")));
        date = form.Date("Payment date", DateOnly.FromDateTime(DateTime.Today)); reference = form.Text("Receipt or reference");
        if (form.ShowDialog() == true) { RefreshBalances(); DuesStatus.Text = "Payment recorded. Any remaining balance stays open."; }
    });
}
