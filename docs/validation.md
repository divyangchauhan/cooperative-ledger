# Windows validation

Updated on 4 December 2026 using synthetic records. The test computer runs Windows 11 Home Single Language x64, build 26300, with .NET SDK 10.0.404. Both the x64 executable and the x86 executable ran on this computer. This does not establish compatibility with a 32-bit Windows installation or with Windows 10.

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
