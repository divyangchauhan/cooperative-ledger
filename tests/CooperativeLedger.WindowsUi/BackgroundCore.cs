using System;
using System.IO;
using System.Linq;
using System.Windows.Automation;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void BackgroundCore()
    {
        Launch();
        Fill("SocietyInput", "UI Test Housing Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword);
        Click("Create administrator"); Status("Society created"); Pass("Initial administrator setup"); Capture("01-register");
        Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Asha Shah"); Fill("JoiningDateInput", "16 July 2024"); Click("Save member"); Status("Member saved");
        Check(Query("SELECT member_id FROM members") == "0012", "Member ID preserves leading zeros");
        Fill("MemberIdInput", "0012"); Fill("MemberNameInput", "Duplicate"); Click("Save member"); Status("already in use"); Pass("Duplicate member ID rejected");
        Click("Cancel"); Click("Yes", "Unsaved member");
        Fill("SearchInput", "asha"); Click("Search"); SelectRow("MembersGrid", "Asha Shah"); Click("Edit selected");
        Fill("MemberNameInput", "Asha S. Shah"); Click("Save member"); Status("Member saved");
        VerifyDues(); VerifyLoans(); VerifyMonthlyLoan(); VerifyMemberDetails();
        Tab("Accounts"); Fill("StaffUsernameInput", "operator"); Fill("StaffPasswordInput", StaffPassword); Fill("StaffConfirmInput", StaffPassword);
        Click("Create staff account"); Status("Staff account created"); Pass("Staff account creation");
        SelectRow("StaffGrid", "operator"); Click("Reset selected staff password");
        FormFill("Reset staff password", "New password", "Reset-staff-password"); FormFill("Reset staff password", "Confirm new password", "Reset-staff-password");
        Capture("background-reset-staff"); Click("Save staff password", "Reset staff password"); Status("Staff password reset");
        Click("Sign out"); Fill("UsernameInput", "operator"); Fill("PasswordInput", StaffPassword); Click("Sign in"); Status("incorrect"); Pass("Old staff password rejected");
        SignIn("operator", "Reset-staff-password"); Tab("Accounts"); Click("Change my password");
        PasswordDialog("Current password", "incorrect-current"); PasswordDialog("New password", StaffPassword); PasswordDialog("Confirm new password", StaffPassword);
        Click("Change password", "Change my password"); Capture("background-password-error");
        Check(Window("Change my password").FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
            .Cast<AutomationElement>().Any(e => e.Current.Name.Contains("current password is incorrect")), "Wrong current password keeps the password form open");
        PasswordDialog("Current password", "Reset-staff-password"); Capture("background-change-password"); Click("Change password", "Change my password"); Status("Password changed");
        Check(!Windows().Any(w => w.Current.Name == "Change my password"), "Own-password change completes and returns to sign-in");
        SignIn("operator", StaffPassword); Tab("Backup and export"); Capture("background-staff-backup");
        Click("Sign out"); SignIn("admin", AdminPassword); Tab("Backup and export"); Capture("background-backup-page");
        Click("Back up now"); Capture("background-backup-dialog", "Save a complete backup"); Click("Cancel", "Save a complete backup");
        Click("Export all to Excel"); Capture("background-export-dialog", "Export all to Excel"); Click("Cancel", "Export all to Excel");
        Console.WriteLine("UNTESTED: Native file entry, collision correction, restore and damaged-database recovery on the isolated desktop.");
        Console.WriteLine($"PASS: {passed} background Windows control checks. No global keyboard or mouse injection.");
        CloseApp();
    }
}
