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
                var testSession = ledger.SignIn("admin", "synthetic-admin-password");
                var legacyMember = ledger.SearchMembers(testSession)[0];
                Require(legacyMember.Terms.Frequency == CooperativeLedger.Domain.MembershipFrequency.Yearly, "New member defaults to yearly membership");
                ledger.SetMembership(testSession, legacyMember.Id, legacyMember.Terms with { Frequency = CooperativeLedger.Domain.MembershipFrequency.Monthly }, legacyMember.Revision);
                tabs.SelectedIndex = 3; await Task.Delay(100); window.UpdateLayout();
                var duesView = (DuesView)Control<ContentControl>(window, "DuesHost").Content;
                ((DatePicker)duesView.FindName("PeriodDate")).SelectedDate = new DateTime(2026, 12, 4);
                Require(Descendants(duesView).OfType<TextBlock>().Any(t => t.IsVisible && t.Text.Contains("administrator", StringComparison.OrdinalIgnoreCase) && t.Text.Contains("01 Dec 2026", StringComparison.Ordinal)), "Staff see fee setup instructions and the required effective date before calculating");
                Require(!Button(window, "Calculate charge").IsEnabled && !Button(window, "Post charge").IsEnabled, "Missing fees disable charge calculation and posting");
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
                var loanMember = ledger.SaveMember(testSession, null, "L0012", "Meera Shah", new(2026, 1, 1));
                var arun = ledger.SaveMember(testSession, null, "L0018", "Arun Patel", new(2026, 1, 1));
                var farah = ledger.SaveMember(testSession, null, "L0024", "Farah Khan", new(2026, 1, 1));
                var testLoan = ledger.RecordLoan(testSession, Guid.NewGuid(), loanMember.Id, "LN-0001", 100000, 12, new(2026, 1, 1), new(2026, 1, 1), CooperativeLedger.Domain.LoanFrequency.Monthly,
                    firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000);
                ledger.EnableMonthlyLoan(testSession, testLoan.Id);
                ledger.RecordLoanPayment(testSession, Guid.NewGuid(), testLoan.Id, new(2026, 2, 10), 5000, "R-1048");
                ledger.RecordLoanPayment(testSession, Guid.NewGuid(), testLoan.Id, new(2026, 3, 1), 500, "R-1050");
                ledger.RecordLoan(testSession, Guid.NewGuid(), arun.Id, "LN-0002", 60000, 10, new(2026, 1, 1), new(2026, 1, 1), CooperativeLedger.Domain.LoanFrequency.Monthly);
                ledger.RecordLoan(testSession, Guid.NewGuid(), farah.Id, "LN-0003", 80000, 12, new(2026, 1, 1), new(2026, 1, 1), CooperativeLedger.Domain.LoanFrequency.Yearly);
                var paidLoan = ledger.RecordLoan(testSession, Guid.NewGuid(), loanMember.Id, "LN-0004", 25000, 0, new(2026, 1, 1), new(2026, 1, 1), CooperativeLedger.Domain.LoanFrequency.Monthly,
                    firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000);
                ledger.EnableMonthlyLoan(testSession, paidLoan.Id); ledger.RecordLoanPayment(testSession, Guid.NewGuid(), paidLoan.Id, new(2026, 1, 2), 25000, "Final receipt");
                tabs.SelectedIndex = 4; await Task.Delay(100); window.UpdateLayout();
                Control<DatePicker>(window, "RegisterDate").SelectedDate = new DateTime(2026, 3, 15);
                var loans = Control<DataGrid>(window, "LoansGrid");
                window.Width = 1180; window.Height = 900; window.UpdateLayout();
                await Capture(window, "loans-layout-b-register");
                Require(loans.Items.Count == 4, "Loan register includes active, setup, yearly and zero posted debt records");
                Control<ComboBox>(window, "LoanFilter").SelectedIndex = 1;
                Require(loans.Items.Count == 1, "Overdue filter uses posted balances at the register date");
                Control<TextBox>(window, "LoanSearch").Text = "LN-0001";
                await Click(window, "Open loan");
                Require(Control<TextBlock>(window, "PrincipalTotal").Text.Contains("96,019.18") && Control<TextBlock>(window, "OverdueTotal").Text.Contains("4,500.00"), "Detail summary matches the approved monthly example");
                await Capture(window, "loans-layout-b-detail");
                CaptureElement((FrameworkElement)Control<ScrollViewer>(window, "DetailScroll").Content, "loans-layout-b-full-card");
                var receiptCount = ledger.GetLoanHistory(testSession, testLoan.Id).Count;
                await CaptureDialog(window, "Record payment", "Loan payment", "loans-layout-b-receipt");
                Require(ledger.GetLoanHistory(testSession, testLoan.Id).Count == receiptCount, "Opening and cancelling the receipt form leaves loan history unchanged");
                Control<TabControl>(window, "LoanTabs").SelectedIndex = 1; window.UpdateLayout(); await Capture(window, "loans-layout-b-history");
                Control<TabControl>(window, "LoanTabs").SelectedIndex = 2; window.UpdateLayout(); await Capture(window, "loans-layout-b-terms");
                Control<TabControl>(window, "LoanTabs").SelectedIndex = 0;
                window.Width = 980; window.Height = 660; window.UpdateLayout(); await Capture(window, "loans-layout-b-minimum-detail");
                Button(window, "Record payment").BringIntoView(); window.UpdateLayout();
                Require(Button(window, "Record payment").TransformToAncestor(window).Transform(new Point(0, 0)).Y < window.ActualHeight, "Scrolling reveals the receipt action at the minimum window");
                await Capture(window, "loans-layout-b-minimum-actions");
                await Click(window, "← Back to loan register");
                Require(Control<TextBox>(window, "LoanSearch").Text == "LN-0001" && Control<ComboBox>(window, "LoanFilter").SelectedIndex == 1, "Back preserves register search and status filter");
                Control<TextBox>(window, "LoanSearch").Clear(); Control<ComboBox>(window, "LoanFilter").SelectedIndex = 2;
                Require(loans.Items.Count == 2, "Setup filter includes unsupported yearly and unconfigured monthly loans");
                loans.SelectedItem = loans.Items.Cast<LoanRegisterRow>().Single(r => r.Reference == "LN-0003");
                loans.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(loans), 0, System.Windows.Input.Key.Enter) { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
                window.UpdateLayout();
                Require(!Control<Button>(window, "PaymentButton").IsEnabled && !Control<Button>(window, "InterestButton").IsEnabled && Control<TabItem>(window, "TermsTab").IsSelected, "Yearly loan shows terms and disables posting actions");
                await Capture(window, "loans-layout-b-yearly");
                await Click(window, "← Back to loan register");
                Control<ComboBox>(window, "LoanFilter").SelectedIndex = 3; await Click(window, "Open loan");
                Require(!Control<Button>(window, "PaymentButton").IsEnabled, "Zero posted debt disables another payment");
                await Click(window, "← Back to loan register"); Control<ComboBox>(window, "LoanFilter").SelectedIndex = 0;
                await Capture(window, "loans-layout-b-minimum-register");
                Require(loans.ActualHeight >= 100, "Loan register remains usable at the minimum window");
                var loanWindow = new LoanLedgerWindow(ledger, testSession, ledger.SearchLoans(testSession).Single(l => l.Loan.Id == testLoan.Id), new(2026, 3, 15)) { Owner = window, Width = 980, Height = 660 };
                loanWindow.Show(); await Task.Delay(100); loanWindow.UpdateLayout();
                Require(Control<DataGrid>(loanWindow, "LoanInstallments").Items.Count == 2, "Member-details shortcut uses the shared loan detail view");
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
                navigationView.ShowMember(historyMember.Id, new(2026,12,4));
                var currentMember = ledger.SearchMembers(testSession).Single(m => m.Id == historyMember.Id);
                ledger.SetMembership(testSession, currentMember.Id, currentMember.Terms with { StartDate = new DateOnly(2026,11,15), Basis = CooperativeLedger.Domain.BillingBasis.Anniversary }, currentMember.Revision);
                Button(navigationWindow, "Refresh balances").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                var navigationGrid = (DataGrid)navigationView.FindName("DuesGrid");
                navigationGrid.SelectedItem = navigationGrid.Items.Cast<CooperativeLedger.Domain.DuesHistoryRow>().First(r => r.Issue == CooperativeLedger.Domain.UnpostedDuesIssue.OverlappingCharge);
                Require(!((Button)navigationView.FindName("CalculateButton")).IsEnabled && ((StackPanel)navigationView.FindName("PaymentPanel")).Visibility == Visibility.Collapsed, "Selecting an overlapping proposal blocks posting and does not open another charge for payment");
                navigationWindow.Close();
                var savingsAccount = ledger.OpenSavingsAccount(testSession, loanMember.Id, new(2026,1,1));
                var savingsPolicy = ledger.SaveSavingsPolicy(testSession, null, "Synthetic savings", new(2026,1,1), 200, 10, 4);
                ledger.EnrollSavings(testSession, savingsAccount.Id, savingsPolicy.SchemeId, new(2026,1,1));
                ledger.RecordSavingsTransaction(testSession, Guid.NewGuid(), savingsAccount.Id, new(2026,1,10), CooperativeLedger.Domain.SavingsTransactionKind.Deposit, 100, "partial");
                ledger.RecordSavingsTransaction(testSession, Guid.NewGuid(), savingsAccount.Id, new(2026,2,10), CooperativeLedger.Domain.SavingsTransactionKind.Deposit, 500, "catch up");
                ledger.RecordSavingsTransaction(testSession, Guid.NewGuid(), savingsAccount.Id, new(2026,2,11), CooperativeLedger.Domain.SavingsTransactionKind.Withdrawal, 150, "withdrawal");
                tabs.SelectedIndex = 5; await Task.Delay(100);
                var savingsView = (SavingsView)Control<ContentControl>(window, "SavingsHost").Content;
                savingsView.ShowMember(loanMember.Id, new(2026,2,11)); window.UpdateLayout();
                ((ScrollViewer)savingsView.FindName("SavingsScroll")).ScrollToBottom(); window.UpdateLayout();
                Require(((TextBlock)savingsView.FindName("SavingsTotals")).Text.Contains("450.00") && ((DataGrid)savingsView.FindName("SavingsTransactions")).Items.Count == 3, "Savings shows the approved deposit and withdrawal example");
                await Capture(window,"savings-minimum-transactions");
                Console.WriteLine("Savings grid height " + ((DataGrid)savingsView.FindName("SavingsTransactions")).ActualHeight);
                Require(((DataGrid)savingsView.FindName("SavingsTransactions")).ActualHeight >= 100, "Savings transaction rows fit the minimum window");
                var globalPolicies = new SavingsPoliciesWindow(ledger, ledger.SignIn("operator", "synthetic-staff-password")) { Owner = window };
                globalPolicies.Show(); await Task.Delay(50); globalPolicies.UpdateLayout();
                Require(((WrapPanel)globalPolicies.FindName("SavingsPolicyActions")).Visibility == Visibility.Collapsed, "Staff can inspect global savings policies but cannot change them");
                Require(((DataGrid)globalPolicies.FindName("SavingsPolicies")).Items.Count == 1, "Global policy list is independent of the selected member");
                await Capture(globalPolicies, "society-savings-policies"); globalPolicies.Close();
                await Capture(window,"savings-minimum-transactions");
                ((TabControl)savingsView.FindName("SavingsTabs")).SelectedIndex = 1; window.UpdateLayout();
                Require(((DataGrid)savingsView.FindName("SavingsContributions")).Items.Count == 3, "Savings includes the prepaid future month");
                Require(((DataGrid)savingsView.FindName("SavingsContributions")).ActualHeight >= 100, "Contribution rows fit the minimum window");
                await Capture(window,"savings-minimum-contributions");
                ((DatePicker)savingsView.FindName("SavingsDate")).Text = "31 February 2026";
                await Click(window,"Refresh savings");
                Require(((DataGrid)savingsView.FindName("SavingsTransactions")).Items.Count == 0 && !((Button)savingsView.FindName("DepositSavingsButton")).IsEnabled, "Invalid savings date clears stale balances and blocks entry");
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

    private static T Control<T>(Window window, string name) where T : FrameworkElement => window.FindName(name) as T ?? Descendants(window).OfType<T>().Single(e => e.Name == name);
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
    private static async Task CaptureDialog(Window owner, string action, string title, string name)
    {
        var captured = new TaskCompletionSource();
        _ = owner.Dispatcher.BeginInvoke(new Action(async () =>
        {
            var dialog = System.Windows.Application.Current.Windows.Cast<Window>().Single(w => w.Title == title);
            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(5);
                while (dialog.ActualWidth == 0 && DateTime.UtcNow < deadline) await Task.Delay(20);
                await Capture(dialog, name); captured.SetResult();
            }
            catch (Exception error) { captured.SetException(error); }
            finally { dialog.Close(); }
        }));
        Button(owner, action).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        await captured.Task;
    }
    private static void CaptureElement(FrameworkElement element, string name)
    {
        element.UpdateLayout();
        var target = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth), (int)Math.Ceiling(element.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        target.Render(element);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(target));
        using var file = File.Create($"artifacts/ui/{name}.png"); encoder.Save(file);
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
