using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void StoreScreenshots()
    {
        Directory.CreateDirectory(Path.Combine(folder, "data"));
        var ledger = new LedgerApplication(new SqliteLedgerStore(Path.Combine(folder, "data", "ledger.sqlite")), new ExcelLedgerExporter());
        ledger.Setup("Sample Housing Society", "admin", AdminPassword);
        var session = ledger.SignIn("admin", AdminPassword);
        var member = ledger.SaveMember(session, null, "0012", "Meera Shah", new(2024, 1, 1));
        ledger.SaveMember(session, null, "0018", "Arun Patel", new(2025, 4, 1));
        ledger.SaveMember(session, null, "0024", "Farah Khan", new(2025, 6, 15));
        ledger.SaveMember(session, null, "0030", "Nikhil Rao", new(2026, 1, 1));
        ledger.AddFeePolicy(session, new(2024, 1, 1), 100, 1200, 1, JoiningChargeMode.FullPeriod);
        foreach (var year in new[] { 2024, 2025, 2026 })
        {
            var dues = ledger.GenerateDues(session, member.Id, new(year, 1, 1));
            ledger.RecordDuesPayment(session, Guid.NewGuid(), dues.Id, new(year, 1, 10), year == 2026 ? 600 : 1200, "F-" + year);
        }
        var loan = ledger.RecordLoan(session, Guid.NewGuid(), member.Id, "LN-0001", 100000, 12, new(2026, 1, 1), new(2026, 1, 1), LoanFrequency.Monthly, firstInstallmentOn: new(2026, 2, 1), agreedInstallment: 5000);
        ledger.EnableMonthlyLoan(session, loan.Id);
        ledger.RecordLoanPayment(session, Guid.NewGuid(), loan.Id, new(2026, 2, 10), 5000, "R-1048");
        ledger.RecordLoanPayment(session, Guid.NewGuid(), loan.Id, new(2026, 3, 1), 500, "R-1050");
        var savings = ledger.OpenSavingsAccount(session, member.Id, new(2026, 1, 1));
        var policy = ledger.SaveSavingsPolicy(session, null, "Monthly savings", new(2026, 1, 1), 200, 10, 0);
        ledger.EnrollSavings(session, savings.Id, policy.SchemeId, new(2026, 1, 1));
        ledger.RecordSavingsTransaction(session, Guid.NewGuid(), savings.Id, new(2026, 1, 10), SavingsTransactionKind.Deposit, 100, "S-001");
        ledger.RecordSavingsTransaction(session, Guid.NewGuid(), savings.Id, new(2026, 2, 10), SavingsTransactionKind.Deposit, 500, "S-002");
        ledger.RecordSavingsTransaction(session, Guid.NewGuid(), savings.Id, new(2026, 2, 11), SavingsTransactionKind.Withdrawal, 150, "W-001");
        ledger.SignOut(session);
        Launch(); SignIn("admin", AdminPassword);
        ((WindowPattern)Window().GetCurrentPattern(WindowPattern.Pattern)).SetWindowVisualState(WindowVisualState.Maximized);
        Thread.Sleep(500);
        CaptureStore("store-01-members");
        Tab("Membership dues");
        // Search selects the only matching member through the actual view.
        Fill("MemberSearch", "Meera");
        Fill("BalanceDate", "15 March 2026"); Click("Refresh balances");
        CaptureStore("store-02-dues");
        Tab("Loans"); Fill("RegisterDate", "15 March 2026"); Fill("LoanSearch", "LN-0001");
        Click("Open loan LN-0001"); CaptureStore("store-03-loan");
        Tab("Savings"); Fill("SavingsSearch", "Meera"); Fill("SavingsDate", "11 February 2026"); Click("Refresh savings");
        CaptureStore("store-04-savings");
        Tab("Backup and export"); CaptureStore("store-05-backup");
        Click("About and privacy");
        Check(Named(Window("About and privacy"), "Privacy policy and support", ControlType.Edit).Current.IsEnabled, "Packaged privacy policy is readable");
        Capture("about-privacy"); Click("Close", "About and privacy");
        CloseApp();
        Console.WriteLine("Store screenshots use synthetic records only: " + folder);
    }

    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr handle, out Rect rect);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr handle, IntPtr context, uint flags);
    private static void CaptureStore(string name, string window = "Cooperative Ledger")
    {
        Thread.Sleep(300);
        var handle = new IntPtr(Window(window).Current.NativeWindowHandle);
        if (!GetClientRect(handle, out var bounds)) throw new InvalidOperationException("Cannot measure app window.");
        using var bitmap = new Bitmap(bounds.Right, bounds.Bottom);
        if (bitmap.Width < 1366 || bitmap.Height < 768) throw new InvalidOperationException("Store capture needs at least 1366 by 768 physical pixels.");
        using var graphics = Graphics.FromImage(bitmap);
        var context = graphics.GetHdc();
        try { if (!PrintWindow(handle, context, 3)) throw new InvalidOperationException("Cannot capture app window."); }
        finally { graphics.ReleaseHdc(context); }
        bitmap.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
    }
}
