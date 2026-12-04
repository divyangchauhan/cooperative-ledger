# Interaction and accessibility assessment, round 2

I reviewed the frozen win-x64 desktop build through the supplied Windows action logs, screenshots and UI Automation state snapshots. I did not read other council reports, prior scores or aggregates. I did not drive the desktop or change product code.

The DLL at `artifacts/ux-round-2/app/CooperativeLedger.Desktop.dll` has SHA256 `A07A83BA1C77E3734DA5E2F3615C5316AD3BFBDD27F4C59C0B60DD71E582DB46`, verified during this review. The driver ran win-x64 on Windows 11 Home Single Language 10.0.26300 x64. No Windows 10 or 32-bit Windows interaction is established.

Scores concern the observed interactions only. A 9 does not establish screen-reader support, physical-keyboard usability or untested exception behavior. The driver follows predetermined actions, so I did not interpret its speed as operator efficiency. Where the image captured only a tooltip, I checked a nearby full-window image and the paired state snapshot. I did not treat a PASS line alone as rendered UX evidence.

## Evidence

- `artifacts/windows-ui-20261204-192521` contains the completed supplement and `artifacts/ux-round-2/journeys.log` its action results.
- `artifacts/windows-ui-20261204-192640` contains the core sequence through initial backup/export and attempted duplicate-filename correction. `artifacts/ux-round-2/ui.log` records the later timeout.
- `artifacts/windows-ui-20261204-193101` adds full-window captures and exception actions through the repeated month-close attempt. `artifacts/ux-round-2/exceptions.log` records the assertion boundary.
- Numeric ranges in cell evidence refer to the corresponding `actions.txt` sequence and available numbered PNG/TXT observations. Screenshots taken before command activation are not treated as proof of its completion.

## Findings requiring changes

- B6. The duplicate Member ID error appears at the bottom of the main window, far from the field. Show it beside Member ID and focus that field without clearing the name or joining date. Core `0015.png` shows the separation.
- C6. The membership-start error says the date precedes joining but does not give the joining date. Focus stays on Save membership. Give the actual earliest date and focus Membership start. Supplement `0154.png` and `0154.txt` establish both facts.
- E6 and G6. Excessive-payment errors retain values but leave focus on Save. The closed-month receipt error also leaves Save focused. Move focus to the invalid amount or date, as the impossible-date and current-password forms already do. Supplement `0051.txt`, `0089.txt`, `0144.png` and core `0170.png` show the difference.
- F6. Duplicate loan rejection leaves Loan reference offscreen and focus on Save loan. Scroll and focus the reference field while retaining the other terms. Expanded supplement `0167.png` shows the obstacle, while `0170.png` demonstrates correct field focus for an invalid installment date.
- D11 and F11. The overview exposes `monthly-principal-v1` and says "1 loans". The loan form says "in this increment". The loan register splits Member ID and Repayment within words. Use plain policy names and singular counts, remove implementation-stage wording and give headings enough width. Core `0180.png` and expanded supplement `0010.png` show these issues.

## Accessibility limits

Injected Tab, Down, Enter and Escape demonstrate the recorded sign-in and member-search shortcuts. They do not establish a complete keyboard-only journey through all workflows. No screen reader, high-contrast theme, alternate scaling, physical society workstation or sustained operator session was tested. Some blank table cells expose model-record text through UI Automation, for example `DuesHistoryRow` in supplement `0056.txt`. That warrants a screen-reader check, but I have not called it an observed screen-reader failure.

The tested invalid date remains visible, receives a red outline and explanatory text, retains the other receipt fields, and returns focus to the date input. The same screen therefore communicates the error through more than color.

## File recovery failure

I2, I6, I7, I10 and I12 remain below 9. Initial backup and Excel export complete, with a timestamp and destination shown. The existing-filename branch does not complete a corrected-name save in the supplied attempts. In `artifacts/windows-ui-20261204-193445/failure.png`, the old `first.sqlite` filename remains selected. The paired `tree.txt` includes the filename warning, and `artifacts/ux-round-2/files-retry.log` ends while waiting for renamed entry. This is an observed failed interaction. The evidence does not isolate whether application dialog handling or the driver owns the focus failure.

Keep the chosen folder and return focus once to an editable filename after rejection. Then demonstrate a corrected name followed by Save, plus Cancel after rejection. I have not inferred that ordinary human filename editing always fails.

## Wrong-financial-entry blockers

No completed interaction in this evidence reproduced a wrong member, period, date or amount being committed. The impossible dues date and impossible optional installment date both remain in their forms with correction instructions. Excessive dues and loan payments are rejected.

The repeated month-close assertion is inconclusive. The driver stopped after the second explicit February close in expanded supplement actions 0197-0199. The coordinating driver reports that its first count ran before dialog closure and that a later read-only inspection found one January and one February interest entry for STAFF-2. I have not treated this as duplicate financial posting or as a completed interaction proof of repeat-close safety.

The unsuccessful file recovery and untested recovery scenarios still prevent this review from claiming acceptance. They are separate from reproduced wrong-financial-entry blockers.

## Untested or incomplete scenarios

- A. Incorrect sign-in with an ordinary login password, administrator reset of a staff password, and restored-account sign-in were not completed. The wrong current password in Change my password is a different, completed case. A10 is unscored.
- B and E. Search/selection persistence was exercised with one member. Switching among several members and competing member selections was not demonstrated.
- D. Year filtering was exercised. The Pending only checkbox and large-register navigation were not exercised.
- G. Closed-month rejection was observed. Correcting that receipt to a later permitted date and completing it in the same form was not.
- H. Repeated explicit close remains inconclusive. The yearly loan appears as register-only in the member overview, but its own disabled posting controls were not exercised. The settled zero-rate loan was inspected, not put through a later explicit close.
- I. Corrected-name backup completion was attempted unsuccessfully. Backup/export cancellation, corrupt restore, cancelled restore, valid restore, the prior safety copy and damaged-database startup recovery were not completed. First successful backup and export do not establish these branches.
- No screen-reader, physical-keyboard, Windows 10, 32-bit Windows, physical removable-media or power-loss evidence is available. No human owner feedback was supplied for this assessment.

## Score matrix

Criterion numbers follow the shared brief. NA means justified not applicable. NT means not tested. The JSON file contains all 108 cells with evidence and the obstacle and improvement for every score below 9.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | NA | 9 | 9 | 9 | 9 | NT | 9 | 9 |
| B | 9 | 9 | 9 | 9 | NA | 8 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 8 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| I | 9 | 8 | 9 | 9 | NA | 6 | 8 | 9 | 9 | 6 | 9 | 6 |

A5, B5 and I5 are not applicable because account setup, identity entry and file operations do not themselves present financial balance categories. Financial interpretation in member details is scored under D. A10 lacks completed account-recovery evidence.

The separate [interaction.json](interaction.json) file is the cell-level record. Scores do not average across workflows.
