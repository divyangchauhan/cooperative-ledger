using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Desktop;

public sealed class SimpleImportSetupWindow : Window
{
    public sealed class ApprovalRow(SimpleApproval value)
    { public string LoanReference { get; } = value.LoanReference; public string ApprovedOn { get; set; } = ""; }
    public sealed class AccountRow(SimpleSavingsSetup value)
    {
        public string MemberId { get; } = value.MemberId;
        public string OpenedOn { get; set; } = value.OpenedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
        public Guid? SchemeId { get; set; }
        public string FirstMonth { get; set; } = "";
    }
    public sealed class OrderRow(SimpleDayOrder value)
    { public string MemberId { get; } = value.MemberId; public string Date { get; } = value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); public bool? DepositsFirst { get; set; } }
    private sealed record PolicyChoice(Guid? Id, string Label) { public override string ToString() => Label; }
    private sealed record OrderChoice(bool? Value, string Label) { public override string ToString() => Label; }
    private bool calculating;
    public ExcelImportReceipt? Receipt { get; private set; }

    public SimpleImportSetupWindow(LedgerApplication ledger, Guid session, SimpleImportSetup setup)
    {
        Title = "Set up simplified import"; Width = 1080; Height = 750; MinWidth = 880; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Style = (Style)FindResource(typeof(Window));
        var root = new DockPanel { Margin = new(24) }; Content = root;
        var top = new StackPanel(); DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        top.Children.Add(new TextBlock { Text = "Set up simplified import", Style = (Style)FindResource("Heading") });
        top.Children.Add(new TextBlock { Text = setup.FileName + "\nEnter missing dates as yyyy-MM-dd. Choose a shared savings policy or balance only for each listed member. Existing assigned accounts keep their policy.", TextWrapping = TextWrapping.Wrap });
        top.Children.Add(new TextBlock { Text = "Loan interest through completed month-end", FontWeight = FontWeights.Bold, Margin = new(0, 12, 0, 0) });
        var through = new TextBox { Text = setup.InterestThrough.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Width = 190, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(through, "Interest through"); AutomationProperties.SetAutomationId(through, "SimpleInterestThrough"); top.Children.Add(through);
        top.Children.Add(new TextBlock { Text = "Include all receipts for the months you close. Savings interest and membership dues are not posted by this import.", TextWrapping = TextWrapping.Wrap, Style = (Style)FindResource("Hint"), Margin = new(0, 0, 0, 12) });
        var footer = new StackPanel { Margin = new(0, 12, 0, 0) }; DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick };
        AutomationProperties.SetAutomationId(error, "SimpleSetupError"); AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Assertive); footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; footer.Children.Add(buttons);
        var cancel = new Button { Content = "Cancel", IsCancel = true }; buttons.Children.Add(cancel);
        var previewButton = new Button { Content = "Calculate and preview", Style = (Style)FindResource("Primary"), IsEnabled = setup.Issues.Count == 0 }; buttons.Children.Add(previewButton);
        var tabs = new TabControl(); root.Children.Add(tabs);
        var approvals = setup.Approvals.Select(a => new ApprovalRow(a)).ToArray(); var accounts = setup.Accounts.Select(a => new AccountRow(a)).ToArray(); var orders = setup.SameDayOrders.Select(o => new OrderRow(o)).ToArray();
        var grids = new List<DataGrid>();
        DataGrid Grid(string title, object items, string hint)
        {
            var panel = new DockPanel { Margin = new(12) };
            var text = new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, 12) }; DockPanel.SetDock(text, Dock.Top); panel.Children.Add(text);
            var grid = new DataGrid { ItemsSource = (System.Collections.IEnumerable)items, IsReadOnly = false, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false };
            AutomationProperties.SetAutomationId(grid, title.Replace(" ", "")); panel.Children.Add(grid); grids.Add(grid); tabs.Items.Add(new TabItem { Header = title, Content = panel }); return grid;
        }
        static DataGridTextColumn Column(string header, string property, bool readOnly = false, double width = 190) => new()
        { Header = header, Binding = new Binding(property) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, IsReadOnly = readOnly, Width = width };
        var approvalGrid = Grid("Loan approval dates", approvals, approvals.Length == 0 ? "All loan approval dates are already supplied." : "Enter the actual approval date for each loan. It must be on or before disbursement.");
        approvalGrid.Columns.Add(Column("Loan reference", "LoanReference", true)); approvalGrid.Columns.Add(Column("Approved on", "ApprovedOn"));
        var accountGrid = Grid("Savings setup", accounts, accounts.Length == 0 ? "No savings setup is needed." : "Opening date cannot be after the first transaction. Policy contributions begin in the first full month you enter. Balance only records deposits and withdrawals without contribution allocation.");
        accountGrid.Columns.Add(Column("Member ID", "MemberId", true, 120)); accountGrid.Columns.Add(Column("Opened on", "OpenedOn", width: 160));
        var policies = new List<PolicyChoice> { new(null, "Choose a policy..."), new(Guid.Empty, "Balance only, no policy") };
        policies.AddRange(setup.Policies.GroupBy(p => p.SchemeId).Select(g => new PolicyChoice(g.Key, g.First().Name)));
        accountGrid.Columns.Add(new DataGridComboBoxColumn { Header = "Shared savings policy", ItemsSource = policies, DisplayMemberPath = "Label", SelectedValuePath = "Id", SelectedValueBinding = new Binding("SchemeId") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, Width = 280 });
        accountGrid.Columns.Add(Column("First contribution month", "FirstMonth", width: 220));
        var orderGrid = Grid("Same-day order", orders, orders.Length == 0 ? "No member has both deposits and withdrawals on the same date." : "The workbook has no times. Choose the actual order for each day below. A withdrawal must have sufficient funds when it happens.");
        orderGrid.Columns.Add(Column("Member ID", "MemberId", true, 120)); orderGrid.Columns.Add(Column("Date", "Date", true, 160));
        orderGrid.Columns.Add(new DataGridComboBoxColumn { Header = "Actual order", ItemsSource = new[] { new OrderChoice(null, "Choose the order..."), new OrderChoice(true, "Deposits before withdrawals"), new OrderChoice(false, "Withdrawals before deposits") },
            DisplayMemberPath = "Label", SelectedValuePath = "Value", SelectedValueBinding = new Binding("DepositsFirst") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, Width = 330 });
        if (setup.Issues.Count > 0)
        {
            var errors = Grid("Workbook errors", setup.Issues, "Fix these errors in the workbook and choose it again. Nothing has been imported."); errors.IsReadOnly = true;
            errors.Columns.Add(Column("Location", "Location", true));
            var message = Column("What to fix", "Message", true); message.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
            message.ElementStyle = new Style(typeof(TextBlock)); message.ElementStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
            errors.Columns.Add(message); errors.RowHeight = double.NaN; tabs.SelectedIndex = tabs.Items.Count - 1;
        }
        else tabs.SelectedIndex = approvals.Length > 0 ? 0 : accounts.Length > 0 ? 1 : orders.Length > 0 ? 2 : 0;
        Closing += (_, e) => { if (calculating) e.Cancel = true; };
        previewButton.Click += async (_, _) =>
        {
            ExcelImportPreview? preview = null;
            try
            {
                foreach (var grid in grids) { if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)) throw new LedgerException("Finish editing the current cell."); }
                DateOnly? Date(string value, string label) => string.IsNullOrWhiteSpace(value) ? null : DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : throw new LedgerException(label + ": use yyyy-MM-dd.");
                var options = new SimpleImportOptions(Date(through.Text, "Interest through") ?? throw new LedgerException("Enter the interest month-end."),
                    approvals.Select(a => new SimpleApproval(a.LoanReference, Date(a.ApprovedOn, "Approval date for " + a.LoanReference))).ToArray(),
                    accounts.Select(a => new SimpleSavingsSetup(a.MemberId, Date(a.OpenedOn, "Opening date for " + a.MemberId), a.SchemeId, Date(a.FirstMonth, "Contribution month for " + a.MemberId))).ToArray(),
                    orders.Select(o => new SimpleDayOrder(o.MemberId, Date(o.Date, "Transaction date")!.Value, o.DepositsFirst)).ToArray());
                calculating = true; previewButton.IsEnabled = cancel.IsEnabled = false; error.Text = "Calculating loan and savings history...";
                preview = await Task.Run(() => ledger.PreviewSimpleExcelImport(session, setup.Id, options));
                error.Text = "";
                var review = new ExcelImportWindow(ledger, session, preview) { Owner = this };
                if (review.ShowDialog() == true) { Receipt = review.Receipt; calculating = false; DialogResult = true; }
            }
            catch (Exception ex) { error.Text = ex.Message; }
            finally
            {
                calculating = false; previewButton.IsEnabled = setup.Issues.Count == 0; cancel.IsEnabled = true;
                if (preview is not null) ledger.CancelExcelImport(session, preview.Id);
            }
        };
    }
}
