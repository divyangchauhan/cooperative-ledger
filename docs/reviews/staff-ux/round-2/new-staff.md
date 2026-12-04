# New staff review, round 2

The completed member, dues and loan journeys give a new operator enough context to perform most routine work. This round does not establish acceptance. Six scored cells remain below 9, and the account, repeat-close and file recovery evidence has gaps.

I reviewed the shared brief, action sequences, UI text captures and screenshots independently. I did not read other council reports, prior scores or aggregates, drive the desktop, or change the product. The accompanying [108-cell JSON](new-staff.json) contains criterion-specific evidence, obstacles and improvements.

The frozen application is the win-x64 build in `artifacts/ux-round-2/app`. The recorded test environment is Windows 11 Home Single Language, 10.0.26300 x64. The desktop DLL SHA256 is `A07A83BA1C77E3734DA5E2F3615C5316AD3BFBDD27F4C59C0B60DD71E582DB46`. No other Windows version or executable architecture is established here.

Evidence comes from these runs.

- `artifacts/windows-ui-20261204-192521` supplies the completed supplemental journeys.
- `artifacts/windows-ui-20261204-192640` supplies the core journey through its unsuccessful filename retry. The later account and restore scenarios did not run.
- `artifacts/windows-ui-20261204-193101` supplies full-window settlement captures, retained loan terms after validation, staff policy restrictions and fee-policy cancellation. It ends at an inconclusive repeated-close assertion.
- `artifacts/windows-ui-20261204-193445` and `artifacts/ux-round-2/files-retry.log` document the unsuccessful filename-entry retry.

Numbered screenshots and TXT files map to each directory's actions.txt. I inspected the PNGs with view_image. Some core PNGs contain only a date tooltip, including 0154, 0160 and 0165. Their control text and actions support the stated balances, while expanded 0093 and 0096 establish the rendered settlement layout. The full close dialog is visible in core 0162. I have not treated a passing assertion as a substitute for a visible screen.

Columns follow the brief's criteria: 1 discoverability, 2 sequence, 3 context, 4 information timing, 5 financial clarity, 6 forms, 7 repeated work, 8 prevention, 9 feedback, 10 recovery, 11 language, 12 first use and exceptions. NT means not tested to a sufficient conclusion. N/A means the workflow presents no financial-entry or balance decision.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | NT |
| B | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 8 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | NT | 9 | 9 | 9 | 9 | 9 |
| I | 9 | NT | 9 | 9 | N/A | NT | NT | 9 | NT | NT | 9 | NT |

The main remaining issues are specific.

- D11, score 8. Core 0180 displays `monthly-principal-v1` in the member overview. A new staff member cannot use that implementation identifier to decide what to do. Show a readable approved-policy name.
- E9, score 8. Supplemental 0041 gives a correct payment confirmation and dated remaining balance, but the global footer still says "Member saved". Clear or update that footer when the payment finishes.
- F4, score 8. Core 0105 keeps a save summary visible, but it omits approval date, first installment date and agreed installment. Staff must scroll through the form to check all immutable terms. Include these values in the review summary, with explicit empty values when omitted.
- F11, score 8. Supplemental 0130 says saved terms cannot be edited "in this increment". Say that saved loan terms cannot be edited, without software delivery terminology.
- G9 and G12, score 8 each. Supplemental and expanded 0089 tell the operator to post unposted interest after entering INR 1,001 against zero-rate SETTLE-1. Changing only the amount to INR 1,000 succeeds at 0091-0093. Separate the overpayment error from pending-interest advice and show the payable limit.

No wrong-financial-entry blocker was observed in the completed actions. The invalid 31 February dues date remained in the form, produced an inline instruction and did not silently save under the previous date. Overpayments, duplicate IDs and references, and closed-month receipts were rejected. This finding covers only those observed cases. The incomplete scenarios below prevent a broader clearance.

A12 is unscored because incorrect sign-in, administrator password reset and restored-credential sign-in were not completed. Pre-sign-in recovery guidance and correction of an incorrect current password were observed. A5 is N/A because account management presents no financial values.

H7 is unscored. Expanded 0194-0199 repeats a February close, but the check failed after reading its first count before dialog closure. The driver owner reported read-only database inspection showing one January and one February interest entry for STAFF-2. That supports treating this as inconclusive evidence, not a duplicate-interest defect. Replay with a completed-dialog boundary and a rendered final ledger. A closed-month rejection was observed in core 0170; correcting that rejected receipt and completing it in the same form was not.

I2, I6, I7, I9, I10 and I12 are unscored because filename recovery never reached a successful renamed save. The first backup and Excel export did complete in core 0197-0202, and core 0199 visibly reports the backup date and destination. File retry 0011 returns to the native dialog with the existing filename; the log then times out waiting for filename entry. This does not establish whether the cause is application behavior or driver focus. Complete that interaction before judging the remaining backup recovery sequence.

The file runs did not establish backup cancellation, corrupt restore, cancelled restore, valid restore, preservation of the pre-restore copy, restored credentials or damaged-database startup recovery. I5 is N/A for the backup interface; this review does not grade exported financial workbook content.

The settled zero-rate loan has a clear zero balance and settlement message in expanded 0096. Actual posting after settlement and a posting attempt against the register-only yearly loan were not completed. Large registers, screen readers, physical society hardware, Windows 10, a 32-bit Windows installation, USB removal and power loss remain untested. Predetermined action timings do not measure a human operator's hesitation. No owner feedback was supplied for this assessment.
