# Foundation validation

Recorded 3 December 2026. All data used here was synthetic. Work remains uncommitted on `feature/native-desktop-foundation` in the fresh Windows repository. The old Ubuntu checkout and its services were not changed.

## Verified

- Release solution build succeeded with zero warnings and errors using SDK 10.0.404.
- All 23 application/persistence/export tests passed on Windows 11 Home Single Language x64, build 26300.
- The same 23 tests passed on Ubuntu 24.04 ARM64 using SDK 10.0.404 in a separate temporary validation directory. They do not require WPF.
- Twelve in-process WPF checks passed on Windows. They cover initial setup, member creation, duplicate-ID feedback, leading-zero editing, case-insensitive search, staff creation, invalid-login feedback, staff sign-in, restricted account/restore controls, persistence across sign-out, and Save/Cancel visibility at the minimum 980 by 660 window size.
- Inspected WPF-rendered captures for setup, member editing, backup/export and account management. Fixed explanatory text wrapping and ensured the member fields and stationary footer fit the minimum window. These captures come from the running WPF visual tree, not an external desktop screenshot.
- The published self-contained Windows x64 executable reached input idle, remained running, created a database in an isolated folder and held an exclusive folder lease. Its loaded `coreclr.dll` came from the distribution directory. This confirms bundled-runtime startup on this Windows machine.
- Backups round-trip records, staff credentials and history. Tests cover restoration onto a fresh database, retention of the previous database, session invalidation, rejected corrupt/foreign/future-version/uninitialized backups, invalid historical timestamps and recovery when the live database cannot open.
- Excel tests inspect the generated XLSX XML as well as workbook contents. They verify leading zeros, dates, historical values, absence of credential hashes/passwords and formulas, and complete row splitting with repeated headings.

## Artifact

`artifacts/CooperativeLedger-0.1.0-win-x64.zip` is the portable distribution. Extract all files and run `CooperativeLedger.Desktop.exe`. It is 69,262,154 bytes.

SHA-256: `E85E31FD21C9DB082C4189AF17DE4E65080CA59015B22A937B8350681198880A`

The unpacked application is also under `artifacts/portable/win-x64`. Artifacts, synthetic databases and rendered captures are ignored by Git.

## Remaining checks

- Windows 10 compatibility, supported editions/builds and the society's actual hardware. The current development host is Windows 11 despite a legacy registry product-name value saying Windows 10.
- Physical keyboard/focus navigation, screen-reader behavior, different display scales, native save/open dialogs and USB removal/failure during a backup.
- Independent desktop inspection. Computer Use failed twice with `failed to launch codex app-server: The system cannot find the path specified. (os error 3)`. WPF interaction tests and rendered captures succeeded; they do not replace these manual checks.
- A complete offline installation and upgrade rehearsal on a clean Windows machine. A portable build exists; a Windows installer and updater do not.
- Full recovery on actual replacement hardware, backup retention practice and a copy kept outside the main computer. No backup schedule runs while the app is closed.
- Windows ARM64 distribution validation.
- Membership billing, loans, approved financial examples, workbook migration and statements. There are no financial calculations in this increment and no claims about printed page breaks or statement PDF output.
- Linear tracking. No Linear integration was available, so the approved scope is recorded locally and no tickets were created or updated.

Application tests and WPF checks are repeatable through `scripts/test.ps1`. The portable startup check used an isolated data directory and stopped its own test process afterwards. No real operator accounts were created.
