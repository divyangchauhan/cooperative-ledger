# Bookkeeper review, round 1

The recorded dues-payment date failure blocks acceptance. The normal receipt journeys preserve useful context and show the amounts a bookkeeper needs, but an impossible date can become a real receipt on a different date without an error.

This is an independent assessment from the perspective of an experienced society bookkeeper. I did not read baseline scores, another reviewer's report or an aggregate. I inspected the shared rubric, approved membership and monthly loan rules, action transitions, UI text and screenshots. I did not operate the desktop or change product code.

## Build and evidence

The supplied frozen build is artifacts/ux-round-1/app, self-contained win-x64. The desktop DLL SHA-256 is FBBC7D95904896E5D378A68506C9A5E523DF8CF6A652FDDB82E11C38F7618DD8. The recorded machine is Windows 11 Home Single Language 10.0.26300 x64. These build and platform facts come from the coordinator's frozen-build record.

Core evidence is artifacts/windows-ui-20261204-191329/actions.txt and its numbered PNG/TXT files. Supplemental evidence inspected is artifacts/windows-ui-20261204-191617 through action 0121, and final artifacts/windows-ui-20261204-191936/actions.txt with its numbered files. The core log is artifacts/ux-round-1/ui.log; final supplemental log is artifacts/ux-round-1/journeys-complete.log.

The reported 68 core UI checks, 84 application tests and 29 WPF layout checks are separate automated evidence. They do not establish natural staff behavior. The final supplemental log says its journeys completed, but action 0144 records a persisted invalid-date probe receipt. That completion label is not a passing validation result.

## Wrong-financial-entry blocker

E6 and E8 score 2. In final supplemental actions 0140-0144, staff enter INR 10 and reference invalid-date-probe, type the impossible date 31 February 2026 and leave the date field. Screenshots 0142 and 0143 show that the date has returned to 04/12/2026, with no error. Save closes the form. Screenshot 0144 reports INR 10 received on 04 Dec 2026 for the March 2026 period, and the action log records one persisted probe receipt.

The date shown after blur is visible, but silently replacing a rejected date is unacceptable for a receipt that cannot be reversed. Staff can reasonably believe their typed date was accepted. Keep invalid text visible, retain amount and reference, show a date error and prevent posting until the operator supplies a valid date. This requires no change to financial rules. Do not solve it by inventing a receipt-reversal workflow.

This is the only demonstrated wrong-financial-entry blocker in the evidence I inspected. Other date fields need the same real interaction probe before they can inherit any assurance from the corrected dues field.

## Scores

Each numbered column is the corresponding criterion in the shared brief. The JSON file contains the observation, exact artifact reference, obstacle and concrete improvement for every cell. Scores cover cited observed portions only. Untested scenarios below remain unscored and do not pass.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 9 | 9 | 9 | 8 | N/A | 9 | 9 | 9 | 9 | 8 | 9 | 8 |
| B | 9 | 9 | 9 | 9 | N/A | 9 | 7 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 8 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 2 | 9 | 2 | 7 | 3 | 9 | 3 |
| F | 9 | 9 | 8 | 8 | 9 | 9 | 8 | 8 | 9 | 9 | 9 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 8 | 9 | 8 | 8 | 9 | 8 |

N/A applies only to financial-clarity cells A5, B5 and I5. Account operations, basic member record entry, and backup/export file handling do not calculate or present monetary balances within those workflow scopes. Member monetary overviews are assessed in D.

## What works for bookkeeping

Dues history separates posted assessments, receipts, outstanding and overdue amounts. It also reports unposted estimates and missing policies separately. The year filter leaves earlier arrears visible. This is enough to explain why a member still owes money without treating unknown historical charges as zero.

The approved monthly loan example displays principal, posted unpaid interest and overdue installments separately, including the warning that installments are part of debt. The late INR 5,000, partial INR 500 and INR 14,500 receipt sequence leads to the expected posted principal and interest. Receipt completion states allocations after saving. I am not requesting an allocation preview.

Payment forms name the member and loan or dues period. Overpayment corrections retain date and reference. Saving a receipt after an older viewed balance date updates the visible dated balance. Month close explains receipt ordering and the inability to reopen before staff choose Post interest.

Backup and Excel export have separate purposes. Restore names the chosen file, explains replacement and changed credentials, and preserves the prior database. Staff restrictions explain which administrator action is needed.

## Remaining obstacles

- F3, F4, F7 and F8 score 8. Core screenshots 0105 and 0136 show the long loan form at Save with member, reference and original principal offscreen. A fixed summary near the stationary Save/Cancel controls would let staff compare the immutable terms with their approval paper without scrolling.
- B7 scores 7. Final supplemental action 0123 records that Down did not select a member after keyboard search. The next action explicitly selects the row through automation. Enter and Escape then work, but this does not establish a keyboard-only member-opening journey. Provide a verified route from search into the result rows.
- A4, A10 and A12 score 8. The sign-in screen gives staff a clear administrator-reset route, while lost-administrator recovery says to use a backup without showing how a signed-out person can reach that recovery. State the supported steps or clearly identify the need for assistance.
- C10 scores 8. The fee form says posted charges stay unchanged, but omits that the saved policy itself cannot be edited. State that before Save and explain adding a later dated policy for future fees. C11 scores 8 because FullPeriod appears as a program-style term. Display Full period.
- G12 and H12 score 8. The zero-rate overpayment error asks staff to post unposted interest, and the zero-debt view asks staff to check unposted interest before treating the loan as settled. For this zero-rate case, state the amount limit and that no principal or interest remains as of the date.
- I7 scores 8. A filename collision returns staff to the application and requires reopening the native dialog. Retain the folder/name and prompt for another filename without overwriting the existing file.
- I9, I10 and I12 score 8. After a corrupt-restore attempt, the error does not explicitly say that the live ledger is unchanged or tell staff to choose another valid backup. The successful safety behavior deserves equally clear feedback.
- E9 scores 7, E10 and E12 score 3. These reflect the invalid-date blocker. Completion succeeds on the substituted date, the typed value is lost, and there is no corrective date message before the irreversible write.

## Untested scenarios and limits

- Full keyboard-only member search, row selection and detail opening did not pass the recorded probe. Later opening uses an automation selection fallback. Physical typing speed, hesitation and staff comprehension were not measured.
- Windows 10, a 32-bit Windows installation, screen readers, physical society hardware and actual USB removal or power loss were not tested.
- Invalid typed dates in loan receipts, month close, fee policies, membership dates, loan terms and member joining dates were not exercised in the supplied finished probes. The dues failure must not be generalized as either a confirmed failure or a pass for those controls.
- Duplicate loan rejection and cancel were observed; correcting the duplicate reference and successfully saving within that same form was not observed.
- Staff fee-policy and restore restrictions were observed. A staff attempt to enable a monthly loan policy was not observed.
- A yearly register-only loan was recorded and shown without calculated balances. Opening that yearly loan's ledger and trying both unavailable posting/payment actions was not observed.
- The supplied close journey shows explicit March close and later closed-month rejection. Repeat close, a rejected close-date correction, and cancelling a populated close form were not exercised.
- Pending-only filtering, returning to a previously filtered history dialog, overlapping membership-period recovery and keyboard selection across a large register were not exercised.
- The zero-rate settled case was observed. Final settlement with nonzero unposted interest was not exercised in these Windows journeys.
- Corrupt backup, overwrite refusal, cancellation, valid restore and damaged-database recovery were observed. Disk-full, access-denied and disconnected-drive failures were not exercised.
- Lost-administrator recovery from an otherwise healthy database while signed out was not exercised. The displayed hint alone does not establish a working recovery route.

No human owner usability feedback is part of this assessment. The requested JSON has 108 cells, including 21 below 9 and three justified N/A cells. The invalid-date blocker prevents acceptance regardless of other scores.
