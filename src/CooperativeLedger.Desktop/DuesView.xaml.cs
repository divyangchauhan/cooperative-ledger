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
    private bool updating;
    private bool reviewed;
    private Guid receiptRequest = Guid.NewGuid();
    private DuesBalance? activeCharge;
    private IReadOnlyList<DuesHistoryRow> history = [];
    private sealed record MemberOption(Member Member, string Subtitle) { public string Label => $"{Member.MemberId} · {Member.FullName}"; }
    private sealed record YearOption(int? Year) { public string Label => Year?.ToString() ?? "All years"; }
    public DuesView(LedgerApplication ledger, Guid session)
    {
        this.ledger = ledger; this.session = session; InitializeComponent();
        updating = true;
        PeriodDate.SelectedDate = BalanceDate.SelectedDate = DateTime.Today;
        updating = false;
        FeeButton.Visibility = ledger.CurrentAccount(session).Role == StaffRole.Administrator ? Visibility.Visible : Visibility.Collapsed;
        Loaded += (_, _) => Execute(Refresh);
    }
    private Member Selected() => (MemberChoice.SelectedItem as MemberOption)?.Member ?? throw new LedgerException("Choose a member.");
    private void Execute(Action action)
    {
        try { action(); }
        catch (Exception e) { DuesStatus.Text = e.Message; }
    }
    public void ShowMember(Guid memberId, DateOnly asOf, DuesHistoryRow? row = null) => Execute(() =>
    {
        updating = true;
        try { MemberSearch.Text = ""; BalanceDate.SelectedDate = asOf.ToDateTime(TimeOnly.MinValue); }
        finally { updating = false; }
        RefreshMembers(memberId);
        var date = row?.BillingPeriod.Start ?? asOf;
        if (row?.Posted is null && date < Selected().Terms.StartDate) date = Selected().Terms.StartDate;
        updating = true; PeriodDate.SelectedDate = date.ToDateTime(TimeOnly.MinValue); HistoryYear.SelectedIndex = 0; PendingOnly.IsChecked = false; updating = false;
        RefreshBalances();
    });
    private void RefreshMembers(Guid? selected = null)
    {
        selected ??= (MemberChoice.SelectedItem as MemberOption)?.Member.Id;
        var balances = ledger.GetDues(session, LedgerForm.Required(BalanceDate));
        var options = ledger.SearchMembers(session, MemberSearch.Text).Select(m => new MemberOption(m,
            $"{m.MemberId} · {DuesDisplay.Money(balances.Where(b => b.Assessment.MemberId == m.Id).Sum(b => b.Outstanding))} unpaid")).ToArray();
        updating = true;
        try { MemberChoice.ItemsSource = options; MemberChoice.SelectedItem = options.FirstOrDefault(o => o.Member.Id == selected) ?? options.FirstOrDefault(); }
        finally { updating = false; }
        MemberCount.Text = options.Length == 0 ? "No matching members." : $"{options.Length} {(options.Length == 1 ? "member" : "members")}";
    }
    private void Refresh()
    {
        RefreshMembers();
        var fees = ledger.GetFeePolicies(session);
        FeeSummary.Text = fees.Count == 0 ? "No fee policy yet. An administrator must set the monthly and yearly amounts."
            : $"{fees.Count} fee policies. Latest from {fees[^1].EffectiveFrom:dd MMM yyyy}. Existing charges retain their recorded fee.";
        RefreshBalances();
    }
    private void RefreshBalances()
    {
        RefreshMembers();
        history = []; activeCharge = null;
        if (MemberChoice.SelectedItem is MemberOption option)
        {
            history = ledger.GetDuesHistory(session, option.Member.Id, LedgerForm.Required(BalanceDate));
            MemberHeading.Text = option.Member.FullName;
            var terms = option.Member.Terms;
            TermsText.Text = $"Member {option.Member.MemberId} · {terms.Frequency} · {terms.Basis} billing";
        }
        else { MemberHeading.Text = "Membership dues"; TermsText.Text = "Find a member to review their dues."; }
        var totals = DuesHistorySummary.From(history);
        UnpaidTotal.Text = DuesDisplay.Money(totals.Outstanding); OverdueTotal.Text = DuesDisplay.Money(totals.Overdue); PaidTotal.Text = DuesDisplay.Money(totals.Paid);
        var year = (HistoryYear.SelectedItem as YearOption)?.Year;
        var years = new[] { new YearOption(null) }.Concat(history.Select(r => r.BillingPeriod.Start.Year).Distinct().OrderDescending().Select(y => new YearOption(y))).ToArray();
        updating = true;
        try { HistoryYear.ItemsSource = years; HistoryYear.SelectedItem = years.FirstOrDefault(y => y.Year == year) ?? years[0]; }
        finally { updating = false; }
        ApplyFilter();
        UpdateAction();
    }
    private void ApplyFilter()
    {
        var year = (HistoryYear.SelectedItem as YearOption)?.Year;
        var rows = history.Where(r => (year is null || r.BillingPeriod.Start.Year == year) && (PendingOnly.IsChecked != true || r.Pending)).OrderByDescending(r => r.BillingPeriod.Start).ToArray();
        updating = true;
        try
        {
            DuesGrid.ItemsSource = rows;
            var date = PeriodDate.SelectedDate is {} d ? DateOnly.FromDateTime(d) : (DateOnly?)null;
            DuesGrid.SelectedItem = rows.FirstOrDefault(r => r.BillingPeriod.Start <= date && r.BillingPeriod.End >= date);
            if (DuesGrid.SelectedItem is {} selected) DuesGrid.ScrollIntoView(selected);
        }
        finally { updating = false; }
        var older = DuesHistorySummary.From(history.Where(r => year is not null && r.BillingPeriod.Start.Year < year));
        OlderDues.Visibility = year is null ? Visibility.Collapsed : Visibility.Visible;
        OlderDues.Text = $"Before {year}: INR {older.Outstanding:N2} unpaid and {older.UnpostedCount} unposted periods. Choose All years to see them.";
        EmptyDues.Text = rows.Length == 0 ? "No periods match this view. Choose another year or clear Pending only."
            : "Select a period in the table. Not posted amounts are estimates; blank amounts need a fee or date review.";
    }
    private void UpdateAction()
    {
        reviewed = false; QuoteText.Visibility = Visibility.Collapsed;
        activeCharge = null; receiptRequest = Guid.NewGuid(); PaymentAmount.Text = PaymentReference.Text = "";
        CalculateButton.IsEnabled = PostButton.IsEnabled = false;
        FeeNotice.Visibility = Visibility.Collapsed; ActionNotice.Text = "";
        PaymentPanel.Visibility = Visibility.Collapsed; ChargePanel.Visibility = Visibility.Visible;
        if (MemberChoice.SelectedItem is not MemberOption option) { ActionHeading.Text = "Choose a member"; return; }
        try
        {
            var date = LedgerForm.Required(PeriodDate);
            if (DuesGrid.SelectedItem is DuesHistoryRow { Issue: UnpostedDuesIssue.OverlappingCharge } overlap)
            {
                ActionHeading.Text = overlap.Period;
                throw new LedgerException("This proposed period overlaps a posted charge. Review Membership dates. Existing charges cannot be replaced.");
            }
            var row = history.FirstOrDefault(r => r.BillingPeriod.Start <= date && r.BillingPeriod.End >= date && r.Posted is not null);
            var period = row?.BillingPeriod ?? MembershipDues.PeriodContaining(option.Member.Terms, date);
            ActionHeading.Text = $"{period.Start:dd MMM yyyy} to {period.End:dd MMM yyyy}";
            if (row?.Posted is {} posted)
            {
                ChargePanel.Visibility = Visibility.Collapsed;
                activeCharge = ledger.GetDues(session, DateOnly.MaxValue).Single(b => b.Assessment.Id == posted.Assessment.Id);
                ActionNotice.Text = $"Due {posted.DueDate:dd MMM yyyy}. Displayed balances are as of {LedgerForm.Required(BalanceDate):dd MMM yyyy}.";
                if (activeCharge.Outstanding <= 0) { ActionNotice.Text += " This charge is fully paid after all recorded receipts."; return; }
                PaymentPanel.Visibility = Visibility.Visible;
                PaymentReview.Text = $"Member {option.Member.MemberId} · {period.Start:dd MMM yyyy} to {period.End:dd MMM yyyy}\nRemaining after all receipts: INR {activeCharge.Outstanding:N2}.";
                PaymentContext.Text = $"{option.Label} · Charge INR {posted.Assessed:N2}. Remaining after all recorded payments: INR {activeCharge.Outstanding:N2}.";
                PaymentAmount.Text = activeCharge.Outstanding.ToString("0.00", CultureInfo.GetCultureInfo("en-IN"));
                PaymentDate.SelectedDate = DateTime.Today;
                return;
            }
            if (!ledger.GetFeePolicies(session).Any(f => f.EffectiveFrom <= period.Start))
                throw new LedgerException($"No fee policy covers this period. {(ledger.CurrentAccount(session).Role == StaffRole.Administrator ? "Choose Add fee policy" : "Ask an administrator to add a fee policy")} effective on or before {period.Start:dd MMM yyyy}.");
            _ = ledger.PreviewDues(session, option.Member.Id, date);
            CalculateButton.IsEnabled = true;
            ActionNotice.Text = "Calculate charge to review the amount before posting. No payment is recorded when you post a charge.";
        }
        catch (LedgerException error) { FeeNotice.Text = error.Message; FeeNotice.Visibility = Visibility.Visible; }
    }
    private void BillingInfo_Click(object sender, RoutedEventArgs e) { BillingTools.IsExpanded = !BillingTools.IsExpanded; BillingTools.BringIntoView(); }
    private void Dues_BringIntoView(object sender, RequestBringIntoViewEventArgs e) { e.Handled = true; }
    private void PeriodAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DuesHistoryRow row })
        {
            DuesGrid.SelectedItem = row;
            ActionCard.BringIntoView();
        }
    }
    private void Search_Changed(object sender, TextChangedEventArgs e) { if (!updating && IsLoaded) Execute(() => { RefreshMembers(); RefreshBalances(); }); }
    private void Choice_Changed(object sender, SelectionChangedEventArgs e) { if (!updating && IsLoaded) Execute(RefreshBalances); }
    private void Balance_Changed(object sender, SelectionChangedEventArgs e) { if (!updating && IsLoaded) Execute(RefreshBalances); }
    private void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (!updating && IsLoaded) Execute(ApplyFilter); }
    private void Pending_Changed(object sender, RoutedEventArgs e) { if (!updating && IsLoaded) Execute(ApplyFilter); }
    private void Period_Changed(object sender, SelectionChangedEventArgs e) { if (!updating && IsLoaded) Execute(() => { ApplyFilter(); UpdateAction(); }); }
    private void Dues_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (updating || DuesGrid.SelectedItem is not DuesHistoryRow row) return;
        Execute(() =>
        {
            var date = row.BillingPeriod.Start;
            if (row.Posted is null && date < Selected().Terms.StartDate) date = Selected().Terms.StartDate;
            updating = true; PeriodDate.SelectedDate = date.ToDateTime(TimeOnly.MinValue); updating = false;
            UpdateAction();
        });
    }
    private void Calculate_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); var quote = ledger.PreviewDues(session, member.Id, LedgerForm.Required(PeriodDate));
        var due = MembershipDues.DueDate(member.Terms, quote.Period, quote.Policy);
        QuoteText.Text = $"{quote.Period.Start:dd MMM yyyy} to {quote.Period.End:dd MMM yyyy}: INR {quote.Amount:N2}. Due {due:dd MMM yyyy}. Active {quote.ActiveDays} of {quote.PeriodDays} days.";
        QuoteText.Visibility = Visibility.Visible; reviewed = true; PostButton.IsEnabled = true;
        DuesStatus.Text = "Preview only. Choose Post charge to add it to the ledger.";
        Dispatcher.BeginInvoke(() => ChargePanel.BringIntoView());
    });
    private void Post_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (!reviewed) throw new LedgerException("Calculate the charge before posting.");
        var balanceDate = LedgerForm.Required(BalanceDate);
        var charge = ledger.GenerateDues(session, Selected().Id, LedgerForm.Required(PeriodDate));
        if (balanceDate < charge.PeriodStart)
        {
            updating = true; BalanceDate.SelectedDate = charge.PeriodStart.ToDateTime(TimeOnly.MinValue); updating = false;
        }
        RefreshBalances();
        DuesStatus.Text = $"Charge recorded: INR {charge.Amount:N2}, due {charge.DueDate:dd MMM yyyy}. Enter a receipt below to record payment.";
    });
    private void Refresh_Click(object sender, RoutedEventArgs e) => Execute(() => { Refresh(); DuesStatus.Text = "Balances refreshed."; });
    private void History_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected();
        var window = new DuesHistoryWindow(ledger, session, member, LedgerForm.Required(BalanceDate)) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true && window.SelectedPeriod is {} row) ShowMember(member.Id, window.BalanceDate, row);
    });
    private void Membership_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        var member = Selected(); var terms = member.Terms;
        DatePicker start = null!, end = null!; ComboBox frequency = null!, basis = null!;
        var form = new LedgerForm(Window.GetWindow(this), "Membership dates", "Save membership", () => ledger.SetMembership(session, member.Id,
            new(LedgerForm.Required(start), end.SelectedDate is {} last ? DateOnly.FromDateTime(last) : null,
                (MembershipFrequency)frequency.SelectedItem, (BillingBasis)basis.SelectedItem), member.Revision));
        form.Hint(member.MemberId + " Â· " + member.FullName + "\nBoth dates are inclusive. Leave the end date empty for ongoing membership. Posted charges stay unchanged.");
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
    private void CancelPayment_Click(object sender, RoutedEventArgs e) { UpdateAction(); DuesStatus.Text = "Payment entry reset. No receipt recorded."; }
    private void Payment_Click(object sender, RoutedEventArgs e) => Execute(() =>
    {
        if (activeCharge is not {} selected) throw new LedgerException("Select an unpaid posted period.");
        var amount = LedgerForm.Amount(PaymentAmount); var date = LedgerForm.Required(PaymentDate);
        _ = LedgerForm.Required(BalanceDate);
        ledger.RecordDuesPayment(session, receiptRequest, selected.Assessment.Id, date, amount, PaymentReference.Text);
        updating = true;
        if (BalanceDate.SelectedDate < date.ToDateTime(TimeOnly.MinValue)) BalanceDate.SelectedDate = date.ToDateTime(TimeOnly.MinValue);
        updating = false;
        RefreshBalances();
        var updated = ledger.GetDues(session, LedgerForm.Required(BalanceDate)).Single(b => b.Assessment.Id == selected.Assessment.Id);
        DuesStatus.Text = $"Payment recorded: INR {amount:N2} on {date:dd MMM yyyy} for {selected.MemberId}, {selected.Period}. Remaining INR {updated.Outstanding:N2}.";
    });
}
