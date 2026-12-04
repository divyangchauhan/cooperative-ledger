using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CooperativeLedger.Application;
using CooperativeLedger.Desktop;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.Desktop.Smoke;

internal static class Program
{
    private static int checks;
    // In-process WPF integration checks using synthetic accounts, never the operator's data.
    [STAThread]
    private static int Main(string[] args)
    {
        var folder = Path.Combine(Path.GetTempPath(), "CooperativeLedger.Desktop.Smoke", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var ledger = new LedgerApplication(new SqliteLedgerStore(Path.Combine(folder, "ledger.sqlite")), new ExcelLedgerExporter());
        var wpf = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        wpf.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/CooperativeLedger.Desktop;component/Theme.xaml", UriKind.Relative) });
        var window = new MainWindow(ledger, folder);
        var result = 0;
        window.Loaded += async (_, _) =>
        {
            try
            {
                await Capture(window, "setup");
                Control<TextBox>(window, "SocietyInput").Text = "Synthetic Housing Society";
                Control<TextBox>(window, "UsernameInput").Text = "admin";
                Control<PasswordBox>(window, "PasswordInput").Password = "synthetic-admin-password";
                Control<PasswordBox>(window, "ConfirmPasswordInput").Password = "synthetic-admin-password";
                await Click(window, "Create administrator");
                Require(Control<TabControl>(window, "Workspace").Visibility == Visibility.Visible, "Setup opens member register");
                Control<TextBox>(window, "MemberIdInput").Text = "0012";
                Control<TextBox>(window, "MemberNameInput").Text = "Asha Shah";
                Control<DatePicker>(window, "JoiningDateInput").SelectedDate = new DateTime(2020, 2, 29);
                await Click(window, "Save member");
                Require(Control<DataGrid>(window, "MembersGrid").Items.Count == 1, "Member saved and listed");
                Control<TextBox>(window, "MemberIdInput").Text = "invalid-date";
                Control<TextBox>(window, "MemberNameInput").Text = "Synthetic invalid date";
                Control<DatePicker>(window, "JoiningDateInput").Text = "31 February 2026";
                await Task.Delay(50); await Click(window, "Save member");
                Require(Control<DataGrid>(window, "MembersGrid").Items.Count == 1
                    && Control<TextBlock>(window, "StatusText").Text.Contains("not a valid date", StringComparison.Ordinal), "Invalid joining date cannot silently save the previous date");
                Control<DatePicker>(window, "JoiningDateInput").SelectedDate = DateTime.Today.AddDays(-1);
                Control<DatePicker>(window, "JoiningDateInput").SelectedDate = DateTime.Today;
                Control<TextBox>(window, "MemberIdInput").Text = "0012";
                Control<TextBox>(window, "MemberNameInput").Text = "Duplicate";
                await Click(window, "Save member");
                Require(Control<TextBlock>(window, "StatusText").Text.Contains("already in use", StringComparison.Ordinal), "Duplicate ID feedback");
                // Restore the empty editor directly so this test does not interact with a native confirmation dialog.
                Control<TextBox>(window, "MemberIdInput").Clear(); Control<TextBox>(window, "MemberNameInput").Clear();
                Control<DatePicker>(window, "JoiningDateInput").SelectedDate = DateTime.Today;
                var grid = Control<DataGrid>(window, "MembersGrid"); grid.SelectedIndex = 0;
                await Click(window, "Edit selected");
                Require(Control<TextBox>(window, "MemberIdInput").Text == "0012", "Leading zeros in editor");
                Control<TextBox>(window, "MemberNameInput").Text = "Asha S. Shah";
                await Click(window, "Save member");
                Control<TextBox>(window, "SearchInput").Text = "asha";
                await Click(window, "Search");
                Require(grid.Items.Count == 1, "Case-insensitive name search");
                var tabs = Control<TabControl>(window, "Workspace"); tabs.SelectedIndex = 2; window.UpdateLayout();
                Control<TextBox>(window, "StaffUsernameInput").Text = "operator";
                Control<PasswordBox>(window, "StaffPasswordInput").Password = "synthetic-staff-password";
                Control<PasswordBox>(window, "StaffConfirmInput").Password = "synthetic-staff-password";
                await Click(window, "Create staff account");
                Require(Control<DataGrid>(window, "StaffGrid").Items.Count == 2, "Staff account creation");
                await Capture(window, "administrator-accounts");
                await Click(window, "Sign out");
                Control<TextBox>(window, "UsernameInput").Text = "operator";
                Control<PasswordBox>(window, "PasswordInput").Password = "wrong-password";
                await Click(window, "Sign in");
                Require(Control<TextBlock>(window, "StatusText").Text.Contains("incorrect", StringComparison.Ordinal), "Invalid login feedback");
                Control<PasswordBox>(window, "PasswordInput").Password = "synthetic-staff-password";
                await Click(window, "Sign in");
                Require(Control<TabControl>(window, "Workspace").Visibility == Visibility.Visible, "Staff sign-in");
                Require(Control<StackPanel>(window, "AdminAccountsPanel").Visibility == Visibility.Collapsed, "Staff cannot see account administration");
                Require(Control<StackPanel>(window, "RestorePanel").Visibility == Visibility.Collapsed, "Staff cannot see restore");
                Require(Control<DataGrid>(window, "MembersGrid").Items.Count == 1, "Records persist across sign-out");
                window.Width = 980; window.Height = 660; window.UpdateLayout();
                var save = Button(window, "Save member"); var cancel = Button(window, "Cancel");
                var saveBottom = save.TransformToAncestor(window).Transform(new Point(0, save.ActualHeight)).Y;
                var cancelBottom = cancel.TransformToAncestor(window).Transform(new Point(0, cancel.ActualHeight)).Y;
                Require(saveBottom < window.ActualHeight && cancelBottom < window.ActualHeight, "Save and Cancel fit the minimum window");
                await Capture(window, "members-minimum-window");
                tabs.SelectedIndex = 1; window.UpdateLayout(); await Capture(window, "backup-export-minimum-window");
                tabs.SelectedIndex = 3; await Task.Delay(100); window.UpdateLayout();
                var duesView = (DuesView)Control<ContentControl>(window, "DuesHost").Content;
                ((DatePicker)duesView.FindName("PeriodDate")).SelectedDate = new DateTime(2026, 12, 4);
                Require(Descendants(duesView).OfType<TextBlock>().Any(t => t.IsVisible && t.Text.Contains("administrator", StringComparison.OrdinalIgnoreCase) && t.Text.Contains("01 Dec 2026", StringComparison.Ordinal)), "Staff see fee setup instructions and the required effective date before calculating");
                Require(!Button(window, "Calculate charge").IsEnabled && !Button(window, "Post charge").IsEnabled, "Missing fees disable charge calculation and posting");
                var testSession = ledger.SignIn("admin", "synthetic-admin-password");
                ledger.AddFeePolicy(testSession, new(2027, 1, 1), 300, 3600, 1, CooperativeLedger.Domain.JoiningChargeMode.FullPeriod);
                await Click(window, "Refresh balances");
                Require(!Button(window, "Calculate charge").IsEnabled, "A future fee policy does not cover the selected period");
                ledger.AddFeePolicy(testSession, new(2020, 1, 1), 290, 3660, 1, CooperativeLedger.Domain.JoiningChargeMode.Prorated);
                await Click(window, "Refresh balances");
                Require(Button(window, "Calculate charge").IsEnabled && !Button(window, "Post charge").IsEnabled, "Covered period requires a preview before posting");
                await Click(window, "Calculate charge");
                Require(((TextBlock)duesView.FindName("QuoteText")).Text.Contains("290.00", StringComparison.Ordinal), "Staff can calculate after administrator fee setup");
                ((DatePicker)duesView.FindName("PeriodDate")).SelectedDate = new DateTime(2020, 2, 29);
                ledger.GenerateDues(testSession, ledger.SearchMembers(testSession)[0].Id, new(2020, 2, 29));
                await Click(window, "Refresh balances");
                tabs.SelectedIndex = 3; await Task.Delay(100); window.UpdateLayout();
                var dues = Descendants(window).OfType<DataGrid>().Single(g => g.Name == "DuesGrid");
                await Capture(window, "dues-overview-minimum-window");
                Console.WriteLine($"Dues table height {dues.ActualHeight}, rows {dues.Items.Count}");
                Require(dues.ActualHeight >= 100 && dues.Items.Count > 1, "Dues table shows records at the minimum window");
                Require(((TextBlock)duesView.FindName("MemberHeading")).FontWeight == FontWeights.Normal, "Selected navigation styling does not make the workspace text bold");
                window.Width = 1180; window.Height = 900; window.UpdateLayout();
                ((ScrollViewer)duesView.FindName("WorkspaceScroll")).ScrollToTop();
                await Capture(window, "dues-layout-a-overview");
                window.Width = 980; window.Height = 660; window.UpdateLayout();
                var payment = Button(window, "Record payment");
                payment.BringIntoView(); await Task.Delay(100); window.UpdateLayout();
                Require(payment.TransformToAncestor(window).Transform(new Point(0, payment.ActualHeight)).Y < window.ActualHeight, "Dues payment button fits the minimum window");
                await Capture(window, "dues-minimum-window");
                tabs.SelectedIndex = 0;
                var historyMember = ledger.SearchMembers(testSession)[0];
                var existingCharge = ledger.GetDues(testSession, new(2020, 12, 31)).Single().Assessment;
                ledger.RecordDuesPayment(testSession, Guid.NewGuid(), existingCharge.Id, new(2020, 3, 1), 10, "history-paid");
                var historyWindow = new DuesHistoryWindow(ledger, testSession, historyMember, new(2020, 12, 31)) { Owner = window, Width = 980, Height = 620 };
                historyWindow.Show(); await Task.Delay(100); historyWindow.UpdateLayout();
                var historyGrid = Control<DataGrid>(historyWindow, "HistoryGrid");
                Require(historyGrid.Items.Count == 11, "History shows every active monthly period in the year");
                Control<CheckBox>(historyWindow, "PendingOnly").IsChecked = true; historyWindow.UpdateLayout();
                Require(historyGrid.Items.Count == 10, "Pending-only history hides paid periods and retains unposted ones");
                Require(historyGrid.ActualHeight >= 100, "History table fits the minimum window");
                await Capture(historyWindow, "history-minimum-window"); historyWindow.Close();
                var testLoan = ledger.RecordLoan(testSession, Guid.NewGuid(), historyMember.Id, "00001", 100000, 12, new(2024, 1, 1), new(2024, 1, 10), CooperativeLedger.Domain.LoanFrequency.Monthly,
                    firstInstallmentOn: new(2024, 2, 1), agreedInstallment: 5000);
                tabs.SelectedIndex = 4; await Task.Delay(100); window.UpdateLayout();
                var loans = Descendants(window).OfType<DataGrid>().Single(g => g.Name == "LoansGrid");
                Console.WriteLine($"Loan table height {loans.ActualHeight}, rows {loans.Items.Count}");
                await Capture(window, "loans-minimum-window");
                Require(loans.ActualHeight >= 100 && loans.Items.Count == 1, "Loan register shows saved terms at the minimum window");
                var loanDetails = Button(window, "View loan details");
                Require(loanDetails.TransformToAncestor(window).Transform(new Point(0, loanDetails.ActualHeight)).Y < window.ActualHeight, "Loan details button fits the minimum window");
                await Capture(window, "loans-minimum-window");
                ledger.EnableMonthlyLoan(testSession, testLoan.Id); ledger.PostLoanInterest(testSession, testLoan.Id, new(2024, 1, 31));
                var loanWindow = new LoanLedgerWindow(ledger, testSession, ledger.SearchLoans(testSession).Single()) { Owner = window, Width = 980, Height = 660 };
                loanWindow.Show(); await Task.Delay(100); loanWindow.UpdateLayout();
                Require(Control<DataGrid>(loanWindow, "LoanInstallments").ActualHeight >= 100, "Monthly installment table fits the minimum window");
                var loanPayment = Button(loanWindow, "Record loan payment");
                Require(loanPayment.TransformToAncestor(loanWindow).Transform(new Point(0, loanPayment.ActualHeight)).Y < loanWindow.ActualHeight, "Loan payment button fits the minimum window");
                await Capture(loanWindow, "loan-ledger-minimum-window"); loanWindow.Close();
                var memberWindow = new MemberDetailsWindow(ledger, testSession, historyMember.Id) { Owner = window, Width = 980, Height = 660 };
                memberWindow.Show(); await Task.Delay(100); memberWindow.UpdateLayout();
                Require(Control<DataGrid>(memberWindow, "MemberDuesGrid").ActualHeight >= 100, "Member details dues fit the minimum window");
                await Capture(memberWindow, "member-details-dues-minimum-window");
                Control<TabControl>(memberWindow, "DetailsTabs").SelectedIndex = 1; await Task.Delay(100); memberWindow.UpdateLayout();
                Require(Control<DataGrid>(memberWindow, "MemberLoansGrid").ActualHeight >= 100, "Member details loans fit the minimum window");
                await Capture(memberWindow, "member-details-loans-minimum-window"); memberWindow.Close();
                var navigationView = new DuesView(ledger, testSession);
                var navigationWindow = new Window { Owner = window, Content = navigationView, Width = 980, Height = 660 };
                var targetPeriod = ledger.GetDuesHistory(testSession, historyMember.Id, new(2026,12,4)).First(r => r.Posted is not null);
                navigationView.ShowMember(historyMember.Id, new(2026,12,4), targetPeriod);
                navigationWindow.Show(); await Task.Delay(100); navigationWindow.UpdateLayout();
                Require(((DataGrid)navigationView.FindName("DuesGrid")).SelectedItem is CooperativeLedger.Domain.DuesHistoryRow selectedDues
                    && selectedDues.Posted?.Assessment.Id == targetPeriod.Posted!.Assessment.Id, "Opening dues before its first load preserves the selected period");
                var amountField = (TextBox)navigationView.FindName("PaymentAmount");
                ((DatePicker)navigationView.FindName("PeriodDate")).SelectedDate = new DateTime(2026,12,4);
                var calculate = (Button)navigationView.FindName("CalculateButton");
                calculate.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Require(((Button)navigationView.FindName("PostButton")).IsEnabled, "Review enables posting for the current member and period");
                ((DatePicker)navigationView.FindName("PeriodDate")).SelectedDate = new DateTime(2026,11,4);
                Require(!((Button)navigationView.FindName("PostButton")).IsEnabled, "Changing period invalidates the reviewed quote");
                calculate.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                ((Button)navigationView.FindName("PostButton")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Require(((StackPanel)navigationView.FindName("PaymentPanel")).Visibility == Visibility.Visible, "Posting opens inline payment for the same period");
                amountField.Text = "40";
                ((DatePicker)navigationView.FindName("PaymentDate")).SelectedDate = new DateTime(2026,11,5);
                ((Button)navigationView.FindName("PaymentButton")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Require(ledger.GetDues(testSession, new(2026,12,4)).Single(b => b.Assessment.PeriodStart == new DateOnly(2026,11,1)).Outstanding == 250, "Inline partial payment saves against the selected period");
                amountField.Text = "250.01";
                ((Button)navigationView.FindName("PaymentButton")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Require(((TextBlock)navigationView.FindName("DuesStatus")).Text.Contains("exceeds") && amountField.Text == "250.01", "Overpayment retains the entry and reports the domain error");
                ((TextBox)navigationView.FindName("MemberSearch")).Text = "no such member";
                Require(((DataGrid)navigationView.FindName("DuesGrid")).Items.Count == 0 && !((Button)navigationView.FindName("CalculateButton")).IsEnabled && ((StackPanel)navigationView.FindName("PaymentPanel")).Visibility == Visibility.Collapsed, "Empty search clears stale member actions");
                ((TextBox)navigationView.FindName("MemberSearch")).Text = "";
                Require(((DataGrid)navigationView.FindName("DuesGrid")).Items.Count > 0, "Clearing search restores member periods");
                var currentMember = ledger.SearchMembers(testSession).Single(m => m.Id == historyMember.Id);
                ledger.SetMembership(testSession, currentMember.Id, currentMember.Terms with { StartDate = new DateOnly(2026,11,15), Basis = CooperativeLedger.Domain.BillingBasis.Anniversary }, currentMember.Revision);
                Button(navigationWindow, "Refresh balances").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                var navigationGrid = (DataGrid)navigationView.FindName("DuesGrid");
                navigationGrid.SelectedItem = navigationGrid.Items.Cast<CooperativeLedger.Domain.DuesHistoryRow>().First(r => r.Issue == CooperativeLedger.Domain.UnpostedDuesIssue.OverlappingCharge);
                Require(!((Button)navigationView.FindName("CalculateButton")).IsEnabled && ((StackPanel)navigationView.FindName("PaymentPanel")).Visibility == Visibility.Collapsed, "Selecting an overlapping proposal blocks posting and does not open another charge for payment");
                navigationWindow.Close();
                Console.WriteLine($"PASS: {checks} WPF interaction/layout checks.");
                Console.WriteLine("Synthetic data folder: " + folder);
                if (args.Contains("--inspect")) { window.Closed += (_, _) => wpf.Shutdown(); return; }
            }
            catch (Exception error) { Console.Error.WriteLine(error); result = 1; }
            window.Close(); wpf.Shutdown();
        };
        wpf.Run(window);
        return result;
    }

    private static T Control<T>(Window window, string name) where T : FrameworkElement => (T)window.FindName(name);
    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i); yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
    private static Button Button(Window window, string content) => Descendants(window).OfType<Button>().Single(b => b.IsVisible && b.Content as string == content);
    private static async Task Click(Window window, string content)
    {
        window.UpdateLayout();
        Button(window, content).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        var timeout = DateTime.UtcNow.AddSeconds(15);
        do
        {
            await Task.Delay(20);
            if (DateTime.UtcNow > timeout) throw new TimeoutException("UI operation did not finish: " + content);
        } while (!Control<Grid>(window, "ContentRoot").IsEnabled);
        window.UpdateLayout();
    }
    private static void Require(bool value, string scenario)
    {
        if (!value) throw new InvalidOperationException(scenario + " failed.");
        checks++;
        Console.WriteLine("PASS: " + scenario);
    }
    private static async Task Capture(Window window, string name)
    {
        await window.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        var target = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        target.Render(window);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(target));
        Directory.CreateDirectory("artifacts/ui");
        using var file = File.Create($"artifacts/ui/{name}.png"); encoder.Save(file);
    }
}
