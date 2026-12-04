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
        var chargeId = (DuesGrid.SelectedItem as DuesBalance)?.Assessment.Id;
        var selected = (MemberChoice.SelectedItem as MemberOption)?.Member.Id;
        var options = ledger.SearchMembers(session).Select(m => new MemberOption(m)).ToArray();
        MemberChoice.ItemsSource = options; MemberChoice.SelectedItem = options.FirstOrDefault(o => o.Member.Id == selected) ?? options.FirstOrDefault();
        var fees = ledger.GetFeePolicies(session);
        FeeSummary.Text = fees.Count == 0 ? "No fee policy yet. An administrator must set the monthly and yearly amounts before posting charges."
            : $"{fees.Count} fee {(fees.Count == 1 ? "policy" : "policies")}. Latest from {fees[^1].EffectiveFrom:dd MMM yyyy}: monthly INR {fees[^1].MonthlyAmount:N2}, yearly INR {fees[^1].YearlyAmount:N2}.\nCalculation uses the policy effective at the selected period start.";
        RefreshBalances();
        DuesGrid.SelectedItem = DuesGrid.Items.Cast<DuesBalance>().FirstOrDefault(b => b.Assessment.Id == chargeId);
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
        var selected = (DuesGrid.SelectedItem as DuesBalance)?.Assessment.Id;
        var rows = ledger.GetDues(session, LedgerForm.Required(BalanceDate)).Where(b => b.Assessment.MemberId == id).ToArray();
        DuesGrid.ItemsSource = rows;
        DuesGrid.SelectedItem = rows.FirstOrDefault(b => b.Assessment.Id == selected);
        EmptyDues.Text = id is null ? "Create a member in Members first, then choose their billing period here."
            : rows.Length == 0 ? "No charges posted for this member. Choose a billing period, calculate its charge, then Post charge. Year and past dues shows unposted periods."
            : $"Posted charges in INR as of {LedgerForm.Required(BalanceDate):dd MMM yyyy}. Select a row to record a payment. Year and past dues also shows unposted periods.";
    }
    private void Choice_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (TermsText is null) return;
        QuoteText.Text = "";
        QuoteText.Visibility = Visibility.Collapsed;
        if (MemberChoice.SelectedItem is MemberOption option)
        {
            DuesStatus.Text = $"Selected {option.Member.MemberId} · {option.Member.FullName}. Choose a period or a posted charge.";
            var terms = option.Member.Terms;
            TermsText.Text = $"{terms.StartDate:dd MMM yyyy} to {(terms.EndDate is {} end ? end.ToString("dd MMM yyyy") : "no end date")}. {terms.Frequency}, {terms.Basis}. "
                + (terms.Basis == BillingBasis.Anniversary ? "Due on the period start date." : "Due on the configured calendar day.");
            if (BalanceDate.SelectedDate is not null) Execute(RefreshBalances);
        }
        else { TermsText.Text = "Choose a member to see membership dates."; }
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
        DuesGrid.SelectedItem = DuesGrid.Items.Cast<DuesBalance>().FirstOrDefault(b => b.Assessment.Id == charge.Id);
        if (DuesGrid.SelectedItem is {} selected) DuesGrid.ScrollIntoView(selected);
        QuoteText.Visibility = Visibility.Collapsed;
        DuesStatus.Text = $"Charge recorded: INR {charge.Amount:N2}, due {charge.DueDate:dd MMM yyyy}. Choose Record payment for the selected charge. Repeating Post charge keeps the existing charge.";
    });
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(() => { Refresh(); DuesStatus.Text = "Balances refreshed."; });
    private void History_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected();
        var window = new DuesHistoryWindow(ledger, session, member, LedgerForm.Required(BalanceDate)) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() != true || window.SelectedPeriod is not {} row) return;
        BalanceDate.SelectedDate = window.BalanceDate.ToDateTime(TimeOnly.MinValue);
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
        form.Hint("Calendar billing follows calendar months or years. Anniversary billing starts on the membership start date and repeats monthly or yearly. Short months use their last day.");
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
        form.Hint("Fees apply to periods starting on or after this date. Saved fee policies cannot be edited; a later policy changes future periods. Posted charges stay unchanged. Anniversary charges are due at the period start. Calendar due days beyond the month's length use its last day.");
        var effectiveFrom = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        if (MemberChoice.SelectedItem is MemberOption selected && PeriodDate.SelectedDate is { Year: >= 1900 and <= 9998 } selectedDate
            && (selected.Member.Terms.Basis == BillingBasis.Calendar || DateOnly.FromDateTime(selectedDate) >= selected.Member.Terms.StartDate))
            effectiveFrom = MembershipDues.PeriodContaining(selected.Member.Terms, DateOnly.FromDateTime(selectedDate)).Start;
        date = form.Date("Effective from", effectiveFrom);
        monthly = form.Text("Monthly fee in INR"); yearly = form.Text("Yearly fee in INR"); day = form.Text("Calendar due day", "1");
        mode = form.Choice("Partial-period fee", JoiningChargeMode.FullPeriod);
        form.Hint("Full period charges the full fee. Prorated uses active calendar days, including the first and last active days, rounded to the nearest paisa.");
        if (form.ShowDialog() == true) { Refresh(); DuesStatus.Text = "Fee policy saved."; }
    });
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (DuesGrid.SelectedItem is not DuesBalance selected) throw new LedgerException("Select a posted charge to record its payment.");
        var current = ledger.GetDues(session, DateOnly.MaxValue).Single(b => b.Assessment.Id == selected.Assessment.Id);
        if (current.Outstanding <= 0) throw new LedgerException("This charge is fully paid. Choose another unpaid period in Year and past dues.");
        var request = Guid.NewGuid(); TextBox amount = null!, reference = null!; DatePicker date = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Dues payment", "Save payment", () =>
            ledger.RecordDuesPayment(session, request, selected.Assessment.Id, LedgerForm.Required(date), LedgerForm.Amount(amount), reference.Text));
        form.Hint($"{selected.MemberId} · {selected.FullName}\n{selected.Period}\nRemaining after all recorded payments: INR {current.Outstanding:N2}.\nSave records a receipt. Corrections and reversals are not available; check the member, period, date and amount.");
        amount = form.Text("Payment in INR", current.Outstanding.ToString("0.00", CultureInfo.GetCultureInfo("en-IN")));
        date = form.Date("Payment date", DateOnly.FromDateTime(DateTime.Today)); reference = form.Text("Receipt or reference");
        if (form.ShowDialog() == true)
        {
            var receiptDate = LedgerForm.Required(date);
            if (BalanceDate.SelectedDate < receiptDate.ToDateTime(TimeOnly.MinValue)) BalanceDate.SelectedDate = receiptDate.ToDateTime(TimeOnly.MinValue);
            RefreshBalances();
            var updated = DuesGrid.Items.Cast<DuesBalance>().Single(b => b.Assessment.Id == selected.Assessment.Id);
            DuesGrid.SelectedItem = updated; DuesGrid.ScrollIntoView(updated);
            DuesStatus.Text = $"Payment recorded: INR {LedgerForm.Amount(amount):N2} on {receiptDate:dd MMM yyyy} for {selected.MemberId}, {selected.Period}. Remaining INR {updated.Outstanding:N2} as of {LedgerForm.Required(BalanceDate):dd MMM yyyy}. "
                + (updated.Outstanding == 0 ? "This period is paid. Choose another period or member to continue." : "This period remains partly unpaid.");
        }
    });
}
