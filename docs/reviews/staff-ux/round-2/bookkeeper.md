# Bookkeeper review, round 2

The ordinary dues and loan journeys give me the member identity, dates and posted balances I need to check an entry. I would not accept this round as complete. Backup filename correction remains unresolved, and several account recovery and restore scenarios have no completed evidence.

I reviewed only the approved membership and monthly-loan specs, the shared brief, shared action logs and captures, and my own notes. I did not inspect other council reviews or aggregates. I did not operate the desktop or change the application. The per-cell evidence and improvements are in [bookkeeper.json](bookkeeper.json).

## Build and method

The supplied frozen build is `artifacts/ux-round-2/app`, win-x64. Supplied DLL SHA256 is `A07A83BA1C77E3734DA5E2F3615C5316AD3BFBDD27F4C59C0B60DD71E582DB46`. The driver ran on Windows 11 Home Single Language 10.0.26300 x64. Windows 10, 32-bit Windows, physical society hardware and screen-reader operation were not tested here.

I inspected PNGs with view_image and read their matching action sequences. Actual UI text supports a few loan observations whose initial PNG captured only a tooltip. The later supplement supplies full-window settlement and staff-permission captures. Automated pass messages, compilation and arithmetic tests are not substitutes for those observations. Driver timings do not measure human hesitation.

Evidence directories:

- `artifacts/windows-ui-20261204-192521` contains the completed first supplement, including retained fields, invalid dates and keyboard member opening.
- `artifacts/windows-ui-20261204-192640` contains the core replay through the backup filename retry. `artifacts/ux-round-2/ui.log` records its timeout.
- `artifacts/windows-ui-20261204-193101` contains the expanded supplement through repeated February close. `artifacts/ux-round-2/exceptions.log` ends at an inconclusive count assertion.
- `artifacts/windows-ui-20261204-193445` contains the second file-recovery attempt. `artifacts/ux-round-2/files-retry.log` records timeout waiting for filename entry.

## Scores

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | Unscored | 9 | 9 | 9 | 9 | Unscored | 9 | 9 |
| B | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| I | 9 | 6 | 9 | 9 | Unscored | 6 | 7 | 9 | 8 | 5 | 9 | 6 |

There are 108 cells, with 105 numerical scores. A5 and I5 are N/A because those workflows do not present financial balances. A10 is not tested for administrator reset and restored-credential recovery. A score applies to the observed criterion and does not turn an untested scenario into a pass. In particular, I10 has an observed recovery failure to score, while restore recovery remains untested.

## What staff can verify

The dues screen distinguishes a calculation preview from posting. The July example shows INR 160 for 16 active days before posting, and repeating Post charge does not add a second charge in the observed sequence. A partial receipt advances the visible balance date and reports INR 40 received with INR 60 remaining. The overpayment form keeps the date and reference while the operator corrects only the amount. An impossible date remains visible, gets an inline explanation and cannot silently use the previous date.

History preserves earlier-year arrears beside the selected year. Missing historical fees appear as Fee needed with blank amounts, separately from known unposted estimates. The member overview distinguishes original loan principal from calculated balances and marks the yearly register-only loan as Not calculated.

Loan receipts name the loan and member before entry. The forms explain date order, automatic posting of earlier months and the limits on corrections. The March close dialog identifies the already closed month and warns that the selected month cannot be reopened. The approved monthly example's UI text shows INR 81,914.86 principal and INR 899.78 posted unpaid interest. The expanded full-window settlement capture shows INR 0.00 principal, posted interest and overdue installments, followed by an explicit settled message.

## Remaining issues

| Cells | Exact obstacle | Improvement |
| --- | --- | --- |
| I2, I6, I7, I9, I10, I12 | Existing-name rejection protects the old file, but both captured retries stop before a renamed backup completes. The second attempt still shows the original path selected. This establishes unresolved interaction, not the underlying cause of the failure. | Return focus to an editable filename, preserve the folder and verify a new name saves in the same dialog. Then verify cancellation and updated last-backup feedback. |
| G12 | SETTLE-1 has a zero interest rate. Entering INR 1,001 against INR 1,000 produces an instruction to post unposted interest before settlement. That instruction does not explain this excess amount. | State the maximum payable amount and ask for a corrected receipt. Include the unposted-interest instruction only when it applies. |
| F11 | The loan entry form says saved terms cannot be edited "in this increment". A bookkeeper should not need development terminology to interpret the restriction. | Say "Saved loan terms cannot be edited. Check the approved agreement before saving." |

## Wrong-financial-entry blockers

No wrong-financial-entry blocker was demonstrated in the completed actions. Invalid dues dates, excess receipts, duplicate loan references and receipts dated in a closed month were rejected. This conclusion covers those observed cases only.

The failed repeated-close assertion does not establish duplicate interest. The driver coordinator reports read-only database inspection found one January entry and one February entry for STAFF-2, and that the first comparison count was read before the dialog closed. I have not treated this coordinator explanation as proof of a completed user journey. Repeat-close verification remains inconclusive.

The backup correction obstacle blocks completion of a protective task. It did not demonstrate a changed ledger or overwritten backup. Unsupported corrections and reversals remain an approved product limit, and this review does not propose new financial rules or an allocation preview.

## Untested or inconclusive cases

- Incorrect sign-in, administrator resetting staff credentials, and signing in with credentials from a restored backup were not completed. The supplement did test a wrong current password during own-password change, correction in place and subsequent keyboard sign-in.
- Renaming after existing-file rejection did not complete. Backup cancellation, corrupt restore, cancelled restore, valid restore, retained prior copy and damaged-database startup recovery were not reached.
- Repeating explicit month close has an inconclusive verification result. The original March close and later closed-month receipt rejection were observed.
- Correcting a closed-month receipt date and saving it without re-entering the other fields was not completed. Amount-only correction on a separate zero-rate loan was completed.
- The evidence shows yearly terms in the register and member overview, plus a staff restriction on an eligible unconfigured monthly loan. It does not complete every unsupported-policy attempt.
- Full keyboard-only financial entry, screen-reader use, power loss, USB removal and denied or full destinations were not tested.
- There is no independent owner usability feedback in this evidence. Council judgment and scripted actions remain separate from owner acceptance.

The local brief records the Linear tracking gap. No commit, push or publication was performed.
