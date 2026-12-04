using System;
using System.IO;

namespace CooperativeLedger.WindowsUi;

internal static partial class Program
{
    private static void FileRecovery()
    {
        Launch(); Fill("SocietyInput", "Synthetic File Recovery Society"); Fill("UsernameInput", "admin");
        Fill("PasswordInput", AdminPassword); Fill("ConfirmPasswordInput", AdminPassword); Click("Create administrator"); Status("Society created");
        Tab("Backup and export"); Click("Back up now"); SaveDialog("Save a complete backup", "first.sqlite"); Status("Backup saved");
        Click("Back up now"); SaveDialog("Save a complete backup", "first.sqlite"); Click("OK", "Choose a new filename");
        SaveDialog("Save a complete backup", "renamed.sqlite"); Status("Backup saved");
        Check(File.Exists(Path.Combine(folder, "first.sqlite")) && File.Exists(Path.Combine(folder, "renamed.sqlite")), "Native backup filename correction preserves both copies");
        Click("Export all to Excel"); SaveDialog("Export all to Excel", "first.xlsx"); Status("Excel export saved");
        Click("Export all to Excel"); SaveDialog("Export all to Excel", "first.xlsx"); Click("OK", "Choose a new filename");
        SaveDialog("Export all to Excel", "renamed.xlsx"); Status("Excel export saved");
        Check(File.Exists(Path.Combine(folder, "first.xlsx")) && File.Exists(Path.Combine(folder, "renamed.xlsx")), "Native export filename correction preserves both copies");
        CloseApp(); Console.WriteLine("PASS: file correction journeys completed.");
    }
}
