using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using CooperativeLedger.Infrastructure;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void ExcelImportJourney()
    {
        var source = new LedgerApplication(new SqliteLedgerStore(Path.Combine(folder, "source", "ledger.sqlite")), new ExcelLedgerExporter());
        source.Setup("Synthetic Excel Society", "source-admin", AdminPassword);
        var sourceSession = source.SignIn("source-admin", AdminPassword);
        var member = source.SaveMember(sourceSession, null, "0012", "Meera Shah", new(2024, 1, 1));
        var account = source.OpenSavingsAccount(sourceSession, member.Id, new(2026, 1, 1));
        var policy = source.SaveSavingsPolicy(sourceSession, null, "Monthly savings", new(2026, 1, 1), 200, 10, 0);
        source.EnrollSavings(sourceSession, account.Id, policy.SchemeId, new(2026, 1, 1));
        source.RecordSavingsTransaction(sourceSession, Guid.NewGuid(), account.Id, new(2026, 1, 10), SavingsTransactionKind.Deposit, 100, "S-001");
        source.RecordSavingsTransaction(sourceSession, Guid.NewGuid(), account.Id, new(2026, 2, 10), SavingsTransactionKind.Deposit, 500, "S-002");
        source.RecordSavingsTransaction(sourceSession, Guid.NewGuid(), account.Id, new(2026, 2, 11), SavingsTransactionKind.Withdrawal, 150, "W-001");
        source.ExportExcel(sourceSession, Path.Combine(folder, "sample.xlsx"));
        File.Copy(Path.Combine(folder, "sample.xlsx"), Path.Combine(folder, "invalid.xlsx"));
        using (var book = new XLWorkbook(Path.Combine(folder, "invalid.xlsx")))
        { book.Worksheet("Members").Cell(2, 4).Value = "31 February 2026"; book.Save(); }

        Launch(); Fill("SocietyInput", "Target Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
        Click("Create administrator"); Status("Society created");
        Tab("Backup and export");
        Click("Save export template"); ExcelFileDialog("Save Excel import template", "template.xlsx", "Save"); Status("Excel import template saved");
        Check(File.Exists(Path.Combine(folder, "template.xlsx")), "Native save dialog creates Excel template");
        Click("Import using export template"); Click("Cancel", "Choose Excel workbook to import");
        Check(Query("SELECT COUNT(*) FROM members") == "0", "Cancelling native workbook selection changes nothing");

        void OpenPreview(string file)
        {
            Click("Import using export template"); ExcelFileDialog("Choose Excel workbook to import", file, "Open"); Window("Review Excel import");
        }
        OpenPreview("invalid.xlsx");
        Check(!Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Invalid workbook disables import confirmation");
        Capture("excel-import-errors"); Click("Cancel", "Review Excel import");
        Check(Query("SELECT COUNT(*) FROM members") == "0", "Invalid preview leaves database unchanged");
        OpenPreview("sample.xlsx");
        Check(Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Valid workbook enables explicit import confirmation");
        ((SelectionItemPattern)Named(Window("Review Excel import"), "Balances after import", ControlType.TabItem).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Capture("excel-import-balances"); Click("Cancel", "Review Excel import");
        Check(Query("SELECT COUNT(*) FROM members") == "0", "Cancelling a valid preview writes no members");
        OpenPreview("sample.xlsx"); Click("Import records", "Review Excel import"); Status("Imported 7 records");
        Check(Query("SELECT member_id FROM members") == "0012", "Confirmed import preserves member ID zeros");
        Check(Query("SELECT COUNT(*) FROM savings_entries") == "6", "Confirmed import saves complete savings history");
        Check(Query("SELECT name FROM society") == "Target Society", "Import preserves the target society");
        Check(Directory.GetFiles(Path.Combine(folder, "data", "BeforeImport"), "*.sqlite").Length == 1, "Import retains a complete safety backup");
        OpenPreview("sample.xlsx");
        Check(!Named(Window("Review Excel import"), "Import records", ControlType.Button).Current.IsEnabled, "Repeat import shows no new records and cannot duplicate them");
        Capture("excel-import-no-duplicates"); Click("Cancel", "Review Excel import");
        Tab("Members"); SelectRow("MembersGrid", "0012"); Pass("Imported member is visible in the register");
        Click("Sign out"); SignIn("admin", AdminPassword); Pass("Target administrator credentials survive Excel import");
        Tab("Accounts"); Fill("StaffUsernameInput", "operator"); Fill("StaffPasswordInput", StaffPassword); Fill("StaffConfirmInput", StaffPassword);
        Click("Create staff account"); Status("Staff account created"); Click("Sign out"); SignIn("operator", StaffPassword); Tab("Backup and export");
        Check(Window().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Import using export template")) == null, "Staff cannot see import controls");
        CloseApp();
        Console.WriteLine($"PASS: {passed} real Excel import Windows UI checks.");
    }

    private static void ExcelFileDialog(string title, string filename, string action)
    {
        var dialog = Window(title);
        var edit = Find(dialog, new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
            new PropertyCondition(AutomationElement.NameProperty, "File name:")));
        var value = (ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern);
        var path = Path.Combine(folder, filename);
        edit.SetFocus();
        // EM_REPLACESEL sends the edit-change notification used by the shell dialog.
        // UIA SetValue changes the displayed text without updating its selected file.
        var handle = new IntPtr(edit.Current.NativeWindowHandle);
        ExcelSendMessage(handle, 0x00B1, IntPtr.Zero, new IntPtr(-1));
        ExcelReplaceSelection(handle, 0x00C2, new IntPtr(1), path);
        Wait(() => value.Current.Value == path, "Excel workbook file name");
        var button = Named(dialog, action);
        var buttonHandle = new IntPtr(button.Current.NativeWindowHandle);
        if (buttonHandle == IntPtr.Zero) throw new InvalidOperationException("Native file action has no window handle.");
        PostMessage(buttonHandle, 0x00F5, IntPtr.Zero, IntPtr.Zero);
        Wait(() => !Windows().Any(window => window.Current.Name == title), "Excel file dialog closes");
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr ExcelSendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExcelReplaceSelection(IntPtr window, uint message, IntPtr wParam, string text);
}
