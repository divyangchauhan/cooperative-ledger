# Staff workflow UX review

This review started from clean `main` at `e10e39abf2d64af7b45a3bef9eb1cb02cd757227`, equal to the fetched `origin/main`. Membership dues, approved monthly loan accounting and the member overview were present. Work is on `feature/staff-workflow-ux`. The initial handoff left changes uncommitted. The owner subsequently accepted the work and requested a PR against `main`.

The [brief](brief.md) defines the scenarios, twelve criteria and acceptance rules. Each round uses three independent reviewers: a new staff operator, a society bookkeeper and an interaction/accessibility reviewer. They received the same frozen executable, ordered action logs and screenshots. Fresh reviewers did not see earlier scores or one another's assessments before submitting.

The council median target was reached after four implementation/review rounds. All 106 applicable final medians are 9/10. Financial clarity is N/A for account and file operations, with written justification from all three reviewers. No final rubric cell is unscored. The reviewers reported no observed wrong persisted financial entry in the supplied final sequences. Work stopped at that point, before the six-round cap. See [every baseline and final score](scores.md). Five individual scores remain at 8 and are retained below.

## Changes for staff

- Member searches, selected rows and balance dates survive common return journeys. Saving a member keeps the result selected. Down and Enter open a member from the keyboard. Empty registers and unmatched searches explain the next action.
- Dues and loan receipt forms keep the member, period or loan identity visible. A receipt entered after the displayed balance date advances that date and shows the resulting balance. A paid charge cannot offer another payment based on an older display date.
- Invalid typed dates stay visible and block saving. Previously WPF could replace an impossible date with the last valid date and save the receipt under that date. Correction retains the amount and reference. Loan summaries mark an invalid date instead of repeating a stale valid value.
- Loan entry keeps the approved terms beside Save. Forms explain immutable terms, register-only loans, policy restrictions and closed-month consequences. Membership forms explain calendar and anniversary periods. Financial estimates remain separate from posted amounts.
- Modal forms focus the first field, retain rejected entries, return focus to date errors and ask before discarding changed fields. The payment form does not require a principal/interest allocation preview.
- Staff password reset has its own named-account form. Wrong current-password entries remain in the password-change dialog for correction. Sign-in explains staff recovery and the absence of administrator self-service recovery.
- Backup and Excel filename collisions reopen the native dialog in the same folder. Existing files stay intact. Rejected restore guidance explains the next step; successful restore retains the previous database and signs out as before.

The palette and typography are unchanged. Domain/application changes only improve error messages. Calculations, allocation, rounding, date conventions, schemas and approved posting behavior are unchanged. Viewing records does not post money. No new financial feature or security system was added.

## Observed task sequences

Counts below are command activations, selections and field entries, not mouse distance, keystrokes or human timing. Scripted drivers cannot measure staff hesitation. The action logs and screenshots show the state the operator receives after each step.

| Journey | Baseline observation | Updated observation |
| --- | --- | --- |
| Resume a selected dues charge and open its receipt | Return to Membership dues, reselect the charge, Record payment. Three steps, supplement actions 0033 to 0036. | Return to Membership dues, Record payment. Two steps, final supplement actions 0033 to 0036. Selection remains on the same charge. |
| Confirm a receipt dated after the displayed balance date | The saved INR 40 receipt left the older displayed balance. Updating the date, refreshing and reselecting required three further actions, baseline supplement 0041 to 0044. | The receipt automatically displays its date and INR 60 remaining. No corrective action is needed. The test later changes to another date deliberately for the next receipt. |
| Correct an overpayment | Change the amount, Save. The existing form already retained the date and reference. | The same two-step correction still works. No regression or claimed step saving. |
| Edit a member found by name | Search and selected row were lost after Save, baseline supplement 0058 to 0064. | Save keeps the useful search and selected member, final supplement 0059 to 0066. |
| Correct an impossible receipt date | Round 1's explicit probe saved using the previous valid date. That was an acceptance blocker. | Save is rejected; the typed date, amount and reference remain. Correcting the date and saving creates exactly one intended receipt. |
| Correct a closed-month loan receipt | Date-order rejection did not direct focus to the correction. | The error explains date ordering, focuses Receipt date and preserves the other fields. A corrected date saves exactly one receipt. |

## Review history

| Assessment | Applicable medians below 9 | Cells with an unscored reviewer | Reason for another round |
| --- | ---: | ---: | --- |
| [Baseline](baseline/medians.md) | 62 | 0 | Lost context, stale balances, unclear financial consequences and recovery friction. |
| [Round 1](round-1/medians.md) | 21 | 2 | An impossible typed date could silently save under the previous valid date. Keyboard and recovery gaps remained. |
| [Round 2](round-2/medians.md) | 9 | 9 | Native file-dialog recovery and incomplete driver evidence prevented acceptance. |
| [Round 3](round-3/medians.md) | 2 | 0 | Membership-period explanation and a stale invalid-date summary needed work. |
| [Round 4, final](round-4/medians.md) | 0 | 0 | Target reached. Stop after this review. |

Round 2 also exposed test-driver issues. Native file dialogs require actual typed input; setting a displayed value through UI Automation did not update the dialog's internal filename. A repeated-close assertion ran before the modal completed. Both driver problems were corrected and rerun. Failed runs remain in the local artifacts. They are not reported as financial defects or successful validation.

## Evidence and reproducibility

[Evidence manifest](evidence/manifest.json) maps each assessment to its complete local capture folders. The repository review folder retains ordered logs and selected screenshots for every stage. Complete numbered PNG and UI Automation text captures remain under ignored `artifacts/windows-ui-*`; the individual reviews cite their action numbers. Some dismissed-window captures failed. Later screenshots and assertions establish the resulting states; absent captures are not treated as visual evidence.

The final executable and test evidence are under `artifacts/ux-round-4`. These builds use Windows 11 Home Single Language x64, build 26300, and .NET SDK 10.0.404. The Windows UI driver launches only its own synthetic data directory. It closes only its own process.

The Release solution build passed with zero warnings or errors. All 84 application tests and 30 WPF checks passed. The actual x64 and x86 executables each passed 69 core UI checks, and the x64 supplemental journeys passed 27 assertions. [Build identity](round-4/build.json) records source hashes and executable architecture. The final Desktop DLL SHA-256 is `5F5824407FE199564AC2DD7E948A2F2E252E8165AEE3B81040A9262543B2DCAE`. The isolated demo contains the same DLL and was launched, signed in and checked for its four synthetic members.

The bundled Computer Use helper failed with `failed to launch codex app-server: The system cannot find the path specified. (os error 3)`. The owner had authorized local Windows UI Automation, which operated the actual application, native dialogs and injected keyboard input.

```powershell
$env:LEDGER_UX_REVIEW = '1'
$env:LEDGER_UX_ROUND = '4'
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet"
.\scripts\build.ps1 -DotNet "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet\dotnet.exe"
.\scripts\test.ps1 -DotNet "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet\dotnet.exe"
& "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet\dotnet.exe" run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/ux-round-4/app/CooperativeLedger.Desktop.exe
& "$env:LOCALAPPDATA\CooperativeLedgerDev\dotnet\dotnet.exe" run --project tests/CooperativeLedger.WindowsUi -c Release -- artifacts/ux-round-4/app/CooperativeLedger.Desktop.exe --journeys
```

Run desktop scenarios sequentially on an unlocked desktop. The test commands create fresh synthetic records. They do not open the default ledger.

## Demo and limits

Run `artifacts/staff-ux-demo/Start-demo.cmd`. Its command always supplies the isolated demo data directory. `CREDENTIALS.txt` in that folder contains the synthetic administrator and operator credentials. The portable application includes the runtime. The demo has a member with historical dues and two loans, a member with no posted history, a member whose membership predates the available fee policies, and a settled zero-rate loan. `starting-demo.sqlite` can restore the original demo through the application's normal restore flow. All demo credentials, databases and binaries remain ignored by Git.

Council judgments, automated checks and owner feedback are separate. The owner subsequently said the app was good and requested a PR. That acceptance does not replace the recorded checks or establish untested scenarios. No claim is made for screen readers, a physical keyboard-only staff session, Windows 10, a 32-bit Windows installation, society hardware, additional display scales, disk-full conditions, USB removal or power loss. Administrator credential loss has no self-service reset. Financial corrections/reversals, yearly loan calculations and other unresolved business rules remain outside this UX task.

## Remaining reviewer observations

These observations remain in the final individual reports. A median does not erase a minority finding.

| Cell and reviewer | Remaining obstacle | Follow-up |
| --- | --- | --- |
| D5, new staff | Member overview lists overdue loan amounts beside principal and interest without the ledger's explanation that overdue installments are already included. | Repeat that explanation beside the overview totals. |
| E5, bookkeeper | The all-posted-charge grid can show an August 2025 charge while the payment/overdue balance date remains December 2024. Its caption calls these posted charges as of that date. | Explain the date cutoff's meaning or advance the display date after posting, without changing financial history or calculations. |
| F11, new staff | Narrow loan-register column headings wrap within words. | Give those headings enough width or deliberate line breaks. |
| G10, new staff | A genuine receipt discovered after its month closes has no supported correction route, and the date-order error does not explain a safe next step. | Keep the actual receipt date. Do not substitute a later date to bypass validation. Backdated correction/reversal rules need owner approval before implementing that operation. |
| I9, interaction | Corrupt-restore feedback conditionally describes the ledger as unchanged after a rejection. | Distinguish a confirmed validation rejection from a failure later in the restore operation, then report the known outcome directly. |

No reviewer observed a wrong persisted financial entry in the final supplied sequences. This does not prove that every possible wrong entry is prevented. The genuine closed-month receipt remains an unresolved business-rule dependency, not an invitation to alter a date or invent a correction transaction.

Linear tools were unavailable. This local brief and the review artifacts are the tracking record; no Linear ticket was created. The next feature increment has not started.
