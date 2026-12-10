param(
    [Parameter(Mandatory)][string]$Executable,
    [Parameter(Mandatory)][string]$Arguments,
    [Parameter(Mandatory)][string]$Log,
    [int]$TimeoutSeconds = 600
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet"
$env:LEDGER_BACKGROUND_REVIEW = '1'
$env:LEDGER_BACKGROUND_LOG = [IO.Path]::GetFullPath($Log)
$env:LEDGER_UX_REVIEW = '1'
Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
public static class LedgerBackgroundDesktop
{
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct Startup {
        public int cb; public string reserved; public string desktop; public string title;
        public int x,y,cx,cy,charsX,charsY,fill,flags; public short show,reservedCount;
        public IntPtr reservedPointer,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo { public IntPtr process,thread; public int pid,tid; }
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, int flags, uint access, IntPtr security);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool CreateProcess(string app, StringBuilder command, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr environment, string directory, ref Startup startup, out ProcessInfo process);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint timeout);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr handle, out uint code);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr handle, uint code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    public static int Run(string executable, string arguments, string directory, int seconds) {
        string name = "LedgerReview_" + Guid.NewGuid().ToString("N");
        // No SwitchDesktop call. The input desktop is never changed.
        IntPtr desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x01ff, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        var startup = new Startup { cb=Marshal.SizeOf(typeof(Startup)), desktop=name };
        ProcessInfo process = new ProcessInfo();
        try {
            if (!CreateProcess(executable, new StringBuilder("\""+executable+"\" "+arguments), IntPtr.Zero, IntPtr.Zero, false, 0x08000000, IntPtr.Zero, directory, ref startup, out process))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            Console.WriteLine("Isolated desktop: " + name + "; process " + process.pid + "; input desktop unchanged.");
            if (WaitForSingleObject(process.process, (uint)(seconds*1000)) != 0) {
                TerminateProcess(process.process, 124);
                throw new TimeoutException("Background review timed out.");
            }
            uint code; GetExitCodeProcess(process.process, out code); return (int)code;
        } finally {
            if (process.thread != IntPtr.Zero) CloseHandle(process.thread);
            if (process.process != IntPtr.Zero) CloseHandle(process.process);
            CloseDesktop(desktop);
        }
    }
}
'@
$reviewExecutable = [IO.Path]::GetFullPath($Executable)
$code = [LedgerBackgroundDesktop]::Run($reviewExecutable, $Arguments, (Get-Location).Path, $TimeoutSeconds)
Get-Content -LiteralPath $env:LEDGER_BACKGROUND_LOG -Tail 12
if ($code -ne 0) { throw "Background review exited $code" }
