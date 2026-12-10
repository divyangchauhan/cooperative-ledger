# Windows validation

## Microsoft Store preparation and ledger folders, 8 December 2026

The [Store verification record](store/verification.md) documents the logo, package assets, installed Windows checks and submission history. The first submission failed policy 10.6.3 for unvirtualizedResources. Version 1.0.1 replaces fixed AppData storage with user-selected ledger folders and removes that capability. Its replacement Store submission is pending. The detailed record distinguishes local validation from certification and lists untested environments.

## Global savings policies follow-up, 6 December 2026

Savings policy management now opens independently of member selection. Administrators create society-wide policies, then assign an existing policy to each member from the available list. Assignment requires an explicit selection and displays the terms effective for the chosen first contribution month.

All 96 application tests and 54 WPF checks passed. The added coverage verifies that a policy can exist before any members, that two members share its definition and later versions, and that their balances remain separate. The Release solution build passed with zero warnings and errors.

The actual x64 and x86 executables each passed 26 Windows UI Automation savings checks on Windows 11 x64. These include creating a policy before members exist, rejecting an assignment without a selection and assigning the same policy to two members without duplicating it. Evidence folders are `artifacts/windows-ui-20261206-163205` and `artifacts/windows-ui-20261206-163329`. Windows 10 and a native 32-bit Windows installation remain untested.

The updated binaries are under `artifacts/savings-policies/win-x64` and `artifacts/savings-policies/win-x86`. The existing `artifacts/savings/demo/Start-demo.cmd` launcher now uses the updated x64 executable with the same isolated demo database. The previously open app and its data were left untouched. No commit, push or release was made. Linear remains unavailable; the local spec is `docs/specs/member-savings.md`.

## Savings increment, 6 December 2026

The `feature/member-savings` increment uses isolated synthetic data. New accounts, configurable dated schemes, enrollment, deposits, withdrawals and oldest-first contribution allocation are covered by 11 additional application tests, for 95 total. Tests assert the owner-approved INR 100 and INR 500 deposits, INR 150 withdrawal, INR 450 closing balance and paid January/February plus prepaid March. They also cover overdrafts, backdated entries, idempotent retries, policy revisions, staff permissions, unallocated pre-enrollment deposits, schema 4 upgrades, backup tampering, restore, Excel and read-only member queries.

The WPF suite passes 53 checks, including yearly membership defaults and savings balances, prepaid rows, staff restrictions, invalid dates and usable grids at the minimum window size. The savings workspace scrolls its right pane while the member list stays visible. Captures are `artifacts/ui/savings-minimum-transactions.png` and `artifacts/ui/savings-minimum-contributions.png`.

The real Windows UI Automation savings journey passed 21 checks on each x64 and x86 executable. It creates accounts and policies, requires an explicit due day, enrolls a member, records the approved example, rejects invalid and out-of-order dates and an overdraft, checks historical balances and allocations, navigates from member details, saves backup/export through native dialogs and verifies restart persistence. Evidence folders are `artifacts/windows-ui-20261206-161757` for x64 and `artifacts/windows-ui-20261206-161926` for x86. Both ran on Windows 11 x64; this does not establish Windows 10 or native 32-bit Windows compatibility.

Repeat the savings journey with `dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/savings/win-x64/CooperativeLedger.Desktop.exe --savings`, or substitute `win-x86`. The full tests and Release build logs are under `artifacts/savings/verification`. The build passed with zero warnings or errors.

The isolated demo launcher is `artifacts/savings/demo/Start-demo.cmd`, with synthetic credentials in the adjacent `CREDENTIALS.txt`. Live data and the previously open application were left untouched. No installer or release was published. SQLite now uses schema 5. Interest calculation/crediting, due days 29 to 31, scheme transfers, enrollment closure and reversals remain outside this increment. Existing monthly membership records remain intact; new members default to yearly membership.

Updated on 4 December 2026 using synthetic records. The test computer runs Windows 11 Home Single Language x64, build 26300, with .NET SDK 10.0.404. Both the x64 executable and the x86 executable ran on this computer. This does not establish compatibility with a 32-bit Windows installation or with Windows 10.

## Staff workflow UX verification

The [staff workflow review](reviews/staff-ux/README.md) records the baseline, independent council assessments and changes on `feature/staff-workflow-ux`. The earlier member-overview verification below remains as historical evidence.

The round 4 Release solution build passed with zero warnings and errors. All 84 application/domain/storage/export tests and 30 in-process WPF checks passed. The added WPF check verifies that an impossible joining date cannot silently save using the previous selected date.

Both self-contained executable architectures passed 69 real Windows UI checks on this Windows 11 x64 host. The x64 run is `artifacts/windows-ui-20261204-195701`, and the x86 run is `artifacts/windows-ui-20261204-200148`. PE machine values were checked as 0x8664 and 0x14c respectively. Logs are in `artifacts/ux-round-4/ui.log` and `ui-x86.log`.

The expanded x64 journeys in `artifacts/windows-ui-20261204-195405` passed 27 assertions and completed. They cover retained selection/search/date context, historical-date receipt completion, corrected amounts, zero-rate settlement, rejected current passwords, injected keyboard sign-in and navigation, declining dirty-form discard, impossible required and optional dates, duplicate loan terms, staff policy restrictions, cancelled fee edits, repeated interest close, and correction of an incorrectly entered closed-month receipt date. The last scenario does not authorize changing the actual date of a genuine historical receipt. Backdated correction rules remain unresolved.

All claimed interaction changes were exercised on the published application. In particular, invalid-date errors preserve the typed date and other fields, focus returns to the date, and the loan review summary says invalid date. Existing backup/export filenames reopen in the same folder for correction. Corrupt, cancelled and successful restore paths retain the documented data behavior. Some transient dismissed-window screenshots failed; ordered logs and later states remain available. No unavailable screenshot is counted as visual proof.

The runnable demo is `artifacts/staff-ux-demo/Start-demo.cmd`. It always passes its isolated `data` directory. The round 4 x64 binary was copied there, launched and signed in as the synthetic administrator; all four seeded members appeared. Its credentials, database, starting backup and binaries are ignored by Git. The owner's default ledger was not used for testing.

This is automated interaction evidence and independent reviewer judgment. It is not owner usability feedback, screen-reader validation or a physical-keyboard staff session. Windows 10, 32-bit Windows, additional display scales, society hardware and interruption of backup by disk failure, USB removal or power loss remain untested.

## Verified

- The Release solution build passed with zero warnings and errors.
- All 84 domain, application, SQLite and Excel tests passed. Financial expected results are literal amounts derived independently from the approved rules. Membership tests cover leap years, inclusive dates, rounding, month-end anniversaries, effective fees, duplicate and overlapping charges, payment retries, partial balances and overpayment rejection. History tests cover a complete monthly year, several annual periods, earlier arrears, unposted/missing-fee periods, membership end dates, payment/date cutoffs and unchanged posted records after term edits. Member details tests verify exact member filtering, dated balances, unconfigured loans, permissions and read-only queries.
- Monthly loan tests reproduce the approved late, partial and extra-principal example. They also cover leap-year denominators, year boundaries, half-paisa rounding, repayment-day closing balances, oldest-installment allocation, final settlement and term shortening. Repeated posting/payment requests preserve records and audit counts. Rejected payments leave no catch-up postings behind. Altered interest amounts and corrupt loan-entry JSON fail backup validation.
- Twenty-nine in-process WPF interaction/layout checks passed. These cover setup, member editing/search, account permissions, sign-in, persistence, missing-fee guidance and pending-only history. Member, dues and loan controls fit the minimum 980 by 660 window. History remains usable at 980 by 620. Member details retain visible dues and loan rows at minimum size. Opening a selected period before the dues view first loads preserves that selection. Rendered captures are under `artifacts/ui`.
- The external Windows UI Automation driver passed 68 checks against each published architecture. It launched the actual executable in an isolated data folder and operated real controls, modal forms, native Save/Open dialogs and confirmation dialogs. History checks verified a whole monthly year, unpaid counts/totals, unposted months, opening a posted period for payment, and earlier arrears beside the yearly view.
- Member details checks used an actual mouse double-click and Enter on the register. They verified posted dues, past/unposted periods, the member's two loans, unknown balances for register-only loans, and navigation to the selected loan and member dues.
- Loan UI checks entered both register-only yearly terms and an eligible monthly loan. They verified search, details, duplicate rejection, administrator policy activation, late and partial receipts, unpaid interest, extra principal, month-end posting and rejection of a receipt into a closed month. The screen displayed INR 81,914.86 principal and INR 899.78 posted interest from the approved example. Full backup restoration retained the loan terms and payment allocations.
- The driver exercised administrator setup, duplicate member feedback, discarded edits, member search/edit, staff creation, administrator password reset, rejection of old credentials, own-password change, role restrictions, restart persistence and second-instance rejection.
- Dues UI checks covered fee setup, prorated preview, duplicate posting, calendar due day 1, partial payment, rejected overpayment, per-member dates, anniversary due dates, yearly rates and preservation of earlier charges. The UI also hid fee administration from staff.
- Backup/export UI checks saved actual files, rejected existing filenames, cancelled dialogs, rejected corrupt backups, cancelled restore, restored records and credentials, retained the previous database and recovered a corrupted live database at startup. Financial payments survived the restore.
- Database tests also cover foreign/future-version/uninitialized backup rejection, invalid history, replacement-computer restoration into a fresh database, schema 1, 2 and 3 upgrades with a safety copy, and restoring older backups without changing those backups. Loan terms, policy assignments, postings and allocations survive restart and restore.
- Excel tests inspect workbook values and XML. They verify ten sheets, leading zeros, dates, linked assessments/payments and loan allocations, approved rates, historical values, absence of credential hashes and formulas, and row splitting with repeated headings.
- Inspected desktop screenshots and WPF captures. An initial dues layout left too little table space; the corrected layout passed the added minimum-window test.

The bundled Computer Use helper could not start. Its error was `failed to launch codex app-server: The system cannot find the path specified. (os error 3)`. The owner explicitly authorized local Windows UI Automation as the alternative. The driver lives in `tests/CooperativeLedger.WindowsUi` and uses synthetic credentials only. It closes its application process after verification.

## Repeatable commands and evidence

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
.\scripts\publish.ps1 -Runtime win-x64
.\scripts\publish.ps1 -Runtime win-x86
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/portable/win-x64/CooperativeLedger.Desktop.exe
dotnet run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/portable/win-x86/CooperativeLedger.Desktop.exe
```

Run UI verification sequentially on an unlocked interactive desktop. Each run prints its `artifacts/windows-ui-*` evidence folder. Latest verification logs are `artifacts/member-details/ui-x64.log` and `artifacts/member-details/ui-x86.log`. Their screenshot folders are `artifacts/windows-ui-20261204-183015` and `artifacts/windows-ui-20261204-183223`. Application and layout logs are `artifacts/member-details/tests.log` and `artifacts/member-details/wpf.log`. Screenshots, test databases, logs and distributions are ignored by Git.

The missing-dues report came from a staff session with no fee policies. The previous screen hid fee setup behind an administrator-only button tooltip and showed a generic error only after calculation. The fix displays role-specific instructions and the required effective date before calculation, disables unconfigured charges and restores calculation after a covering policy exists. A regression test first failed on the missing staff guidance, then passed for absent fees, a future-only policy and a covering policy. The user's fee amounts and records were not changed.

## Portable distributions

Extract the entire ZIP and run `CooperativeLedger.Desktop.exe`. The .NET runtime is included. These are portable builds, not installers.

| Build | File | Bytes | SHA-256 |
| --- | --- | ---: | --- |
| x64 | `artifacts/CooperativeLedger-0.1.0-win-x64.zip` | 69,357,391 | `5EC0A1A27AF18AADF45BF9ECAA5EDD7711AD375702464B5FC06B203A14F727D1` |
| x86 | `artifacts/CooperativeLedger-0.1.0-win-x86.zip` | 64,297,669 | `6399818BB5E58DB5FE4073D1B80823B7A797B9D867084588289E4D829DB099CC` |

## Remaining checks and scope

- Windows 10, the society's actual hardware, a clean offline installation and an upgrade rehearsal on a separate machine remain untested. Windows 7 cannot run the current .NET 10 application and is not supported by these builds.
- Physical keyboard-only navigation, screen-reader use and additional display scales need testing. Automated control access does not establish their usability.
- Physical USB removal during a backup, power loss, replacement hardware and the operator's off-computer backup routine remain untested. Local safety copies are not an off-computer backup. No backup job runs while the application is closed.
- A Windows installer and updater are not implemented.
- Automated billing, late fees, adjustments/reversals, yearly loan calculations, custom first-due-date arrangements, workbook migration and statements remain outside this increment. Loan views use posted installments and balances; they do not show a projected future payoff schedule. No A4 statement pagination or PDF output has been validated.
- No Linear tool was available. Specs remain in `docs/specs`; no tickets were created or updated.

## Membership dues layout A, 4 December 2026

Implemented on `feature/membership-dues-workspace`, based on main at `9c7d3d3`. Tested on Windows 11 Home Single Language x64, build 26300, with the user-local .NET SDK 10.0.404. Windows 10 and a 32-bit Windows installation were not tested for this change.

- Release solution build passed with zero warnings and errors. All 84 application tests passed.
- 38 WPF interaction and layout checks passed. New coverage includes calculation review invalidation, inline partial payment, overpayment entry retention, empty member search, selection from member details and overlapping proposals.
- The final portable x64 app passed 18 membership checks through Windows UI Automation. Evidence is in `artifacts/windows-ui-20261204-221403`. The earlier supplemental journey run in `artifacts/windows-ui-20261204-221146` also passed, including impossible typed receipt dates, correction without losing the amount/reference and navigation back to the selected period.
- Inspected rendered captures at the 980 by 660 minimum window size. The member list remains visible while the right pane scrolls to the payment form. Overview and payment captures are in `artifacts/ui/dues-overview-minimum-window.png` and `artifacts/ui/dues-minimum-window.png`.

These checks use isolated synthetic data. No production records were used. The build produced a local portable ZIP; no release was published.

### Visual correction after prototype comparison

The owner reported that the first WPF implementation did not visually match prototype A. Compared the packaged-app screenshot with a fresh HTML render. Added the white detail card, pale selection, bordered member tiles with unpaid amounts, status badges, row actions, rounded controls, full-width receipt reference and right-aligned payment actions. Changed workspace navigation to an underline and stopped table selection from scrolling the member heading out of view.

The visual pass passed 84 application tests, 39 WPF checks and the Release solution build with no warnings. The added WPF check catches selected navigation styles leaking bold text into the workspace. Actual WPF captures are `artifacts/ui/dues-layout-a-overview.png` and `artifacts/ui/dues-minimum-window.png`.

Live inspection of the user's open window could not run: both available desktop helpers failed with "failed to launch codex app-server: The system cannot find the path specified. (os error 3)". This pass used WPF-rendered captures instead. The earlier 18 native UI checks apply to the preceding implementation; the corrected package has not repeated that native run. Native calendar and year controls remain Windows controls, and the real screen retains filters omitted from the prototype.

Corrected local package: `artifacts/portable/layout-a-visual`. Review screenshots are in `docs/reviews/membership-dues/`.


## Loans option B, 4 December 2026

Implemented locally on feature/loans-workspace-b, based on main at 21ed425 after membership PR 4. Tested on Windows 11 Home Single Language x64, build 26300, using .NET SDK 10.0.404. Windows 10 and 32-bit Windows were not tested.

- The final Release solution build passed with zero warnings and errors. All 84 application tests passed. Financial operations and their worked-example expectations did not change.
- All 46 WPF interaction and layout checks passed. Loan coverage includes register filters, the approved balance example, back navigation preserving search and filter, yearly terms, disabled posting actions, zero posted debt, cancellation without writes and the shared member-details shortcut. Captures cover 1180 by 900 and the 980 by 660 minimum window.
- The final self-contained x64 build passed 14 real Windows UI Automation loan checks. These cover disbursement fields, full rate precision, duplicate references, cancelled entry, enabling the monthly policy, late and partial payments, extra principal, month closing and rejection of a closed-month receipt. Native evidence is in artifacts/windows-ui-20261204-231335.
- Compared fresh HTML renders of option B with actual WPF renders of the register, full detail card, history, terms and receipt form. Review images are in docs/reviews/loans-workspace. The detail image renders the complete scroll content; it is not a claim that the whole card fits at minimum height. At smaller heights the card scrolls while navigation remains available.
- The UI retains editable balance dates and native Windows date/dropdown controls. No posted debt replaces the prototype's Paid status because unposted interest can remain. The desktop navigation order stays consistent with the existing app.

All checks used isolated synthetic data. The local portable build is artifacts/portable/loans-layout-b. The owner requested a PR after these checks. No release was published. Linear tools were unavailable; the scope is recorded in docs/specs/loans-workspace.md.

## Excel import, 10 December 2026

Implemented locally on feature/excel-import, based on e0ba8a9. Tested on Windows 11 Home Single Language x64, build 26300, with .NET SDK 10.0.404. Windows 10 and native 32-bit Windows were not tested. All records were synthetic.

- Release solution build passed with zero warnings and errors.
- All 136 application tests passed, including 29 Excel import cases. These cover complete export/import/export, split and older exports, 100 manually entered members, leading zeros, native Excel dates, exact skips, conflicts, malformed links, monetary precision, overpayment, overdraft, future savings dates, session ownership, cancellation, expiry, stale previews and transaction rollback. Independent expected results include INR 600 dues unpaid, INR 450 savings, INR 96,019.18 loan principal, INR 395.68 posted interest and INR 4,500 overdue.
- All 54 existing WPF interaction and layout checks passed.
- The final self-contained x64 build passed 14 actual Windows UI Automation checks. Native save/open dialogs, invalid preview, valid preview cancellation, confirmation, backup creation, repeat import, register refresh, retained administrator credentials and staff restrictions passed. The test targets native dialog controls directly and does not type into other applications.
- Inspected the errors, balances and duplicate-only preview captures in artifacts/windows-ui-20261210-215248-43032. Error rows wrap, the full INR 450 savings balance appears, and confirmation is disabled for errors and duplicate-only workbooks. This does not establish testing on every display scale or Windows version.

The local app is artifacts/excel-import-app/CooperativeLedger.Desktop.exe. The native save-dialog check generated the blank template at artifacts/windows-ui-20261210-215248-43032/template.xlsx. No release was published. Linear tools were unavailable; docs/specs/excel-import.md records the scope.

## Simplified Excel import, 10 December 2026

The Backup/export workspace now has separate import and template-save options for the full export format and the approved simplified workbook. Tested on Windows 11 Home Single Language x64, build 26300, using isolated synthetic records. Windows 10 and native 32-bit Windows were not tested.

- All 157 application tests passed, including 21 simplified-import cases. Independent expected results cover INR 96,019.18 loan principal, INR 395.68 posted interest, INR 4,500 overdue and INR 450 savings. The extra-principal example expects INR 81,914.86 principal and INR 899.78 interest. Tests cover dated transaction replay, contribution allocation, missing setup, malformed workbooks, duplicate prevention, session ownership, stale setup and cancelled imports.
- All 54 WPF interaction and layout checks passed. The Release solution build completed with zero warnings and errors, and the self-contained x64 publish succeeded.
- The final app passed 14 actual Windows UI checks for export-format import in artifacts/windows-ui-20261210-222507-55644 and 11 for simplified import in artifacts/windows-ui-20261210-222533-35972. Checks include native file dialogs, missing approval feedback, editable savings setup, calculated preview cancellation, confirmation, saved financial results, safety backup, repeat import and register refresh.
- Visually inspected the setup and calculated-balances captures from artifacts/windows-ui-20261210-222056-10940. The savings policy fields, resulting balances and confirmation actions were readable. This does not establish testing at every display scale or with a screen reader.

Simplified import uses the existing approved monthly-loan calculations. It asks for missing approval dates, savings opening dates, contribution policies and ambiguous same-day savings order. It does not credit savings interest or generate membership dues. Savings interest rules remain unresolved; membership charges remain a separate reviewed operation.

The final local app is artifacts/simple-import-app/CooperativeLedger.Desktop.exe. The native save check generated blank-simple.xlsx in the final simplified UI evidence folder. No installed app or real ledger was changed, and no release was published. Linear tracking remains unavailable; docs/specs/excel-import.md contains the implementation contract.

## Regular installer 1.0.2, 10 December 2026

Built the regular per-user Windows installer and Store bundle from the local Excel-import worktree. The installer has no Demo label, database, workbook, preset account or development launch argument. It contains both architectures, chooses x64 on x64 Windows and x86 on x86 Windows, and includes the .NET runtime. The app version is 1.0.2; the Store version is 1.0.2.0. No commit, push or Store submission was made.

- Release solution build passed with zero warnings and errors. The preceding 157 application tests and 54 WPF checks cover the unchanged application behavior; this packaging pass changes version metadata and adds installer scripts.
- Installed the final installer into an isolated verification folder on Windows 11 Home Single Language x64, build 26300. All 428 installed payload files matched the clean x64 publish by SHA-256. Verified the normal Start menu shortcut, empty launch arguments, version, support link and uninstall registration.
- The installed x64 app passed 14 actual ledger-location checks and 11 simplified-import checks. Evidence is in artifacts/windows-ui-20261210-223857-64568 and artifacts/windows-ui-20261210-223929-24940. A temporary test ledger was created outside the installation; none was bundled in the installer.
- Reinstalling and uninstalling preserved the test database bytes. After another clean installation, the app reopened that retained ledger with its original credentials and member. Evidence is in artifacts/windows-ui-20261210-224015-66860. The temporary installation was then uninstalled. Installation logs and deliverable hashes are in artifacts/installer-verification-1.0.2. This tests same-version reinstall, not an upgrade from an older regular installer.
- The x86 published app passed 11 simplified-import checks under Windows 11 x64 in artifacts/windows-ui-20261210-223732-61752. Physical x86 Windows, Windows 10, ARM64 and a machine without a preinstalled .NET runtime remain untested.
- MakeAppx validated both MSIX packages and the bundle. Inspected both manifests and archives: the correct reserved identity, version 1.0.2.0, only runFullTrust, and no database, workbook, test credentials or signing keys. Core app files match between installer and Store builds for each architecture. WACK and Store certification were not run for this build.

The direct installer is unsigned. Store packages are unsigned upload artifacts; these checks do not establish Store publication. The existing demo installation, open app and real records were preserved.

| File copied to Downloads | Bytes | SHA-256 |
| --- | ---: | --- |
| CooperativeLedger-1.0.2-Setup.exe | 92,305,966 | EA42943A08A59DD33A23608178B74BBB83AF2CEAAB7A534ABDE970A70DD4FA53 |
| CooperativeLedger-1.0.2.0.msixbundle | 132,347,223 | CCED0AE585E7C34F63A684F3ED16CD0ABA2B722DE3274EEC629552107135722C |
