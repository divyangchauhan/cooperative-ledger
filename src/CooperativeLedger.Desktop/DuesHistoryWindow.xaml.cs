using System.Windows;
using System.Windows.Controls;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public partial class DuesHistoryWindow : Window
{
    private readonly LedgerApplication ledger;
    private readonly Guid session;
    private readonly Member member;
    private IReadOnlyList<DuesHistoryRow> history = [];
    private bool refreshing;
    private sealed record YearOption(int? Year) { public string Label => Year?.ToString() ?? "All years"; }
    public DuesHistoryRow? SelectedPeriod { get; private set; }
    public DateOnly BalanceDate => LedgerForm.Required(HistoryDate);

    public DuesHistoryWindow(LedgerApplication ledger, Guid session, Member member, DateOnly asOf)
    {
        this.ledger = ledger; this.session = session; this.member = member;
        InitializeComponent(); HistoryMember.Text = $"{member.MemberId} · {member.FullName}";
        HistoryDate.SelectedDate = asOf.ToDateTime(TimeOnly.MinValue);
        Loaded += (_, _) => Reload();
    }
    private void Reload()
    {
        try
        {
            refreshing = true;
            var selectedYear = (HistoryYear.SelectedItem as YearOption)?.Year;
            history = ledger.GetDuesHistory(session, member.Id, LedgerForm.Required(HistoryDate));
            var years = new[] { new YearOption(null) }.Concat(history.Select(r => r.BillingPeriod.Start.Year).Distinct().OrderDescending().Select(y => new YearOption(y))).ToArray();
            HistoryYear.ItemsSource = years; HistoryYear.SelectedItem = years.FirstOrDefault(y => y.Year == selectedYear) ?? years[0];
            ApplyFilter();
        }
        catch (Exception e)
        {
            history = []; HistoryGrid.ItemsSource = null; HistoryTotals.Text = e.Message;
            HistoryUnposted.Text = OlderDues.Text = "";
        }
        finally { refreshing = false; }
    }
    private void ApplyFilter()
    {
        var year = (HistoryYear.SelectedItem as YearOption)?.Year;
        var rows = history.Where(r => year is null || r.BillingPeriod.Start.Year == year).ToArray();
        var totals = DuesHistorySummary.From(rows);
        HistoryTotals.Text = $"Posted dues: {totals.PendingCount} unpaid {(totals.PendingCount == 1 ? "period" : "periods")}, {totals.OverdueCount} overdue. Outstanding INR {totals.Outstanding:N2} · Overdue INR {totals.Overdue:N2}\nAssessed INR {totals.Assessed:N2} · Paid INR {totals.Paid:N2}";
        HistoryUnposted.Text = $"Not posted: {totals.UnpostedCount} periods. Known estimates INR {totals.Estimated:N2}. Fee needed: {totals.MissingFeeCount}. Date review needed: {totals.ReviewCount}.";
        HistoryHint.Text = totals.MissingFeeCount > 0 ? "Fee needed: ask the administrator to add a policy effective on or before the period start. Select the period and Open selected period to see the required date."
            : totals.ReviewCount > 0 ? "Review dates: a proposed period overlaps a posted charge. Open Membership dates to review the billing basis; existing charges cannot be replaced."
            : "Select a period and Open selected period to post a charge or record its payment. Reading this history changes no records.";
        var older = DuesHistorySummary.From(history.Where(r => year is not null && r.BillingPeriod.Start.Year < year));
        OlderDues.Visibility = year is null ? Visibility.Collapsed : Visibility.Visible;
        OlderDues.Text = $"Before {year}: {older.PendingCount} unpaid posted periods, INR {older.Outstanding:N2} outstanding, and {older.UnpostedCount} unposted periods. Choose All years to see them.";
        HistoryGrid.ItemsSource = rows.Where(r => PendingOnly.IsChecked != true || r.Pending).ToArray();
    }
    private void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (!refreshing && IsLoaded) ApplyFilter(); }
    private void Pending_Changed(object sender, RoutedEventArgs e) { if (!refreshing && IsLoaded) ApplyFilter(); }
    private void Date_Changed(object sender, SelectionChangedEventArgs e) { if (IsLoaded) Reload(); }
    private void Refresh_Click(object sender, RoutedEventArgs e) => Reload();
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryGrid.SelectedItem is not DuesHistoryRow row) { HistoryHint.Text = "Select a billing period first."; return; }
        if (row.Issue == UnpostedDuesIssue.OverlappingCharge)
        {
            HistoryHint.Text = "This proposed period overlaps a posted charge. Review the member's billing dates; it cannot be posted again.";
            return;
        }
        SelectedPeriod = row; DialogResult = true;
    }
}
