# Interaction and accessibility review, round 4

I reviewed the frozen Windows 11 x64 evidence independently. I did not read another review, an aggregate or a previous round. I did not control the desktop or change application code.

There are 108 cells. Of these, 105 score 9, one scores 8 and two are N/A. The remaining issue concerns the outcome message after a corrupt restore. I did not observe a wrong-financial-entry blocker.

## Evidence and scope

The reviewed Desktop DLL SHA256 is `5F5824407FE199564AC2DD7E948A2F2E252E8165AEE3B81040A9262543B2DCAE`. The parent confirmed the core capture complete before I finalized scores. Both supplied runs launched the win-x64 executable at `artifacts/ux-round-4/app/CooperativeLedger.Desktop.exe`, PE machine 0x8664, on Windows 11 Home Single Language x64 build 26300. Architecture confirmation came from the parent. This report does not assess the separate x86 run.

Core evidence is `artifacts/windows-ui-20261204-195701/actions.txt`, its numbered PNG/TXT captures and `artifacts/ux-round-4/ui.log`. Supplemental evidence is `artifacts/windows-ui-20261204-195405/actions.txt`, its numbered PNG/TXT captures and `artifacts/ux-round-4/journeys.log`. Action numbers in the JSON refer to these ordered logs. A numbered PNG or TXT refers to that specific capture. I inspected the sequences and full screenshots rather than treating PASS assertions as UX scores.

I visually inspected core screenshots 0024, 0026, 0033, 0037, 0071, 0092, 0119, 0157, 0165, 0168, 0183, 0198, 0202, 0208, 0260, 0261 and 0283. I visually inspected supplemental screenshots 0001, 0018, 0051, 0056, 0093, 0105, 0146, 0172, 0175 and 0209. I also read the numbered UI Automation text for setup, details, date errors, password outcomes and restore outcomes.

Scores cover the supplied UI Automation interactions, injected key journeys, visible focus and error handling. They do not establish screen-reader announcements, a full keyboard-only path through every financial form, physical-keyboard operation, high-contrast mode, Windows 10 or a 32-bit Windows installation. The predetermined driver's elapsed times do not measure human hesitation. These untested capabilities are not counted as passes. Criterion 7 scores the observed action economy and the particular keyboard/focus evidence cited in each cell.

Some captures were unavailable, as recorded in the action logs. In particular, startup confirmation/completion captures 0284-0285 are unavailable. I used the visible recovery prompt at 0283 and the later recorded outcomes at 0289-0290; I do not claim to have inspected the missing dialogs. H10 scores visible Cancel and the irreversible-action warning, not an exercised cancellation of an edited month-close form.

## Remaining obstacle

I9, feedback and completion, scores 8. Core 0261 shows the failed corrupt restore and says, "If the backup was rejected, the current ledger is unchanged." The user has just received a rejection and needs a definite account of what happened. The action sequence confirms that the current records survived. Use a rejection-specific message that states the backup was rejected, the current ledger is unchanged and another valid backup can be chosen. Retain a separate message for a failure where the outcome is unknown.

The failure message does provide a next step, so I12 remains 9. This is an outcome-clarity problem, not evidence that the restore damaged records.

## Wrong-financial-entry blockers

None observed in the supplied sequences. The impossible receipt date remains visible, receives focus and cannot silently save under the previous date. The loan review summary marks an invalid optional installment date. Closed-month receipt rejection retains the amount and reference, then one receipt saves after date correction. Payment dialogs identify the member and period or loan. Completion advances historical balance views to include the saved receipt.

This finding is limited to the tested cases. It does not prove protection against every possible financial-entry mistake.

## Workflow judgments

A. The setup and account flow exposes recovery guidance before sign-in. Injected Tab and Enter sign-in succeeds, and the current-password error preserves the new password.

B. The member register explains its details shortcuts. Search, selection and the member-details date survive the exercised navigation. The no-history view distinguishes absent posted balances from missing fee periods.

C. The fee and membership forms explain effective dates, inclusive membership, billing basis and historical-charge preservation where staff enter those values. Missing-policy guidance supplies an exact required effective date.

D. The year filter retains a visible earlier-arrears summary. Member details distinguish calculated balances from register-only original amounts. The operator can open a selected period or loan without retyping its identity.

E. Preview and Post have different actions and messages. Overpayment and impossible-date errors preserve the receipt fields. The receipt completion makes the new dated balance visible.

F. The loan form scrolls, but member identity, a review summary and Save/Cancel remain visible in the invalid-date capture. The summary marks the date invalid. The yearly and unconfigured staff ledgers explain the reason for disabled actions.

G. The receipt dialog names the loan and member and explains allocation and closed-month consequences. Correcting only the date retains the other fields. Settlement completion shows zero principal and its posted allocation.

H. The month-close form explains receipt ordering and unavailable reversal before posting. Repeating the close leaves history unchanged. The ledger distinguishes posted interest, principal and overdue installments.

I. Native file flows recover from name collisions and permit cancellation. Restore confirms the selected backup, replacement and use of restored credentials. The corrupt-backup outcome needs the definite wording described above.

## Cell scores

Criteria follow the twelve numbered criteria in the shared brief. Each row below has its own cited observation in `interaction.json`.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| B | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 8 | 9 | 9 | 9 |

A5 is N/A because account operations do not present financial balances or amounts. I5 is N/A because file backup/export/recovery does not present a financial-entry or calculation form. This does not exempt either workflow from error prevention or recovery assessment.

## A evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0001-0006 and artifacts/windows-ui-20261204-195405/ 0001.png show one setup form with society, username, password and confirmation. Accounts is a named main tab in artifacts/windows-ui-20261204-195701/ 0198.png.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0193-0198, 0219-0225 and 0236-0243 follow create staff, select staff, reset password, then sign in. The own-password change ends at sign-in with the next step stated in 0240.txt.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/ 0198.png identifies the society and signed-in administrator above the staff list; 0220-0225 reset the selected operator. artifacts/windows-ui-20261204-195405/ 0105.png keeps the society visible before sign-in.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/ 0105.png explains staff reset under Accounts, no email recovery and the administrator credential keeper before the user enters credentials.

5. Financial clarity, N/A. N/A: account creation and password changes do not display or post financial balances. artifacts/windows-ui-20261204-195701/ 0193-0198 and 0219-0243 are identity operations.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/ 0001.png shows labels and the eight-character rule. artifacts/windows-ui-20261204-195405/ 0115-0119 retains the entered new password when the current password is corrected.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/ 0120-0121 uses injected Tab and Enter to complete sign-in. artifacts/windows-ui-20261204-195405/ 0117-0119 corrects only the current password without repeating the new password.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0225-0233 rejects the old password after reset and accepts the replacement. artifacts/windows-ui-20261204-195701/ 0237 hides staff administration from staff; artifacts/windows-ui-20261204-195405/ 0117 preserves the change form after an incorrect current password.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0198.png says Staff account created and shows operator in the list. artifacts/windows-ui-20261204-195701/ 0240.txt says Password changed and asks for sign-in with the new password.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/ 0117-0119 retains the change-password form after error. artifacts/windows-ui-20261204-195405/ 0105.png explains the available recovery route and the absence of administrator reset.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195405/ 0001.png and 0105.png consistently use administrator, staff, username and password. artifacts/windows-ui-20261204-195701/ 0198.png labels creation and reset with specific actions.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/ 0105.png provides recovery guidance before sign-in. artifacts/windows-ui-20261204-195701/ 0273-0276 verifies credentials from the restored backup, following the restore warning in 0260.png.

## B evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0024.png puts View details, Edit selected and New member below the register and explicitly explains double-click and Enter.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0007-0024 follows creation, duplicate rejection, cancel, search and edit without leaving Members. artifacts/windows-ui-20261204-195701/ 0177-0191 opens details and returns to dues for the same member.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/ 0059-0066 preserves Meera search and selection after editing; 0220-0231 preserves search, selection and the member-details balance date after another tab.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0024.png shows leading-zero ID, full name and joining date in the register. artifacts/windows-ui-20261204-195405/ 0018.png gives a clear no-loans message and identifies unposted periods.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195405/ 0018.png distinguishes assessed, paid, outstanding and overdue zeros from 36 unposted periods needing fees. artifacts/windows-ui-20261204-195701/ 0183.png separates calculated loan balances from the register-only loan.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/ 0024.png labels ID, full name and joining date and explains leading zeros. artifacts/windows-ui-20261204-195701/ 0012-0017 rejects the duplicate without silently replacing the existing member.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/ 0122-0126 uses injected Down and Enter to select and open a search result, then Escape to return. artifacts/windows-ui-20261204-195701/ 0179 and 0191 separately exercise double-click and Enter.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0012-0017 rejects duplicate 0012. artifacts/windows-ui-20261204-195701/ 0024.png names the selected saved member, and artifacts/windows-ui-20261204-195405/ 0229-0231 retains that selection after navigation.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0024.png shows the edited Asha S. Shah row and a completion message naming 0012 and the next View details action.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/ 0016-0017 confirms discarding the duplicate draft. artifacts/windows-ui-20261204-195405/ 0125-0126 opens details and returns with Escape; 0229-0231 resumes the same search and details date.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0024.png uses member, full name and joining date consistently; its row shows 16 Jul 2024 and preserves 0012 as text.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/ 0018.png names the no-loan state and explains missing fee history. artifacts/windows-ui-20261204-195701/ 0015 rejects the duplicate; artifacts/windows-ui-20261204-195405/ 0229 covers a multi-member register.

## C evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0026.png names Add fee policy directly in the missing-policy instruction and exposes Membership dates beside the period selector.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0025-0037 first explains missing fees, then adds a dated policy and calculates. artifacts/windows-ui-20261204-195701/ 0067-0088 changes membership basis and frequency before posting the corresponding period.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/ 0026.png identifies 0012 and the chosen period. artifacts/windows-ui-20261204-195701/ 0071.png repeats Asha's identity in Membership dates; the resulting dues screen retains the member.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0033.png explains effective dates, unchanged posted charges and prorating. artifacts/windows-ui-20261204-195701/ 0071.png explains inclusive dates, open-ended membership and calendar versus anniversary billing before Save.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0033.png labels monthly and yearly INR and inclusive active-day prorating. artifacts/windows-ui-20261204-195701/ 0037.png shows INR 160 for 16 of 31 days; 0087-0088 preserves historical assessments after policy changes.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/ 0033.png orders effective date, monthly/yearly fees, due day and partial-period rule. artifacts/windows-ui-20261204-195701/ 0071.png labels start/end and billing choices; artifacts/windows-ui-20261204-195405/ 0152-0157 rejects a start before joining in the same form.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/ 0076-0087 adds the next dated policy and changes frequency through nearby commands. artifacts/windows-ui-20261204-195405/ 0182-0186 cancels a draft policy without forcing a new selection or altering history.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0026-0027 disables Calculate and Post while fees are missing. artifacts/windows-ui-20261204-195701/ 0088 preserves historical assessments; 0235 restricts policy changes to the administrator.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0034-0037 returns from Save to a usable charge preview. artifacts/windows-ui-20261204-195701/ 0072, 0075 and 0087 records the changed membership dates and the correct period-start due dates.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/ 0033.png warns that saved fee policies cannot be edited. artifacts/windows-ui-20261204-195405/ 0182-0186 confirms discarding an edited policy and leaves fee history unchanged.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0033.png and 0071.png explain calendar, anniversary and partial-period terms in the forms that use them. INR and explicit date labels remain consistent.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/ 0026.png gives the exact latest effective date needed for a missing policy. artifacts/windows-ui-20261204-195405/ 0110-0111 covers a staff member with a missing historical policy and artifacts/windows-ui-20261204-195701/ 0235 verifies staff restrictions.

## D evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0026.png exposes Year and past dues beside charge actions. artifacts/windows-ui-20261204-195701/ 0024.png describes View details as the way to see a member's dues and loans.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0056-0065 opens history, selects a period and opens its payment form. artifacts/windows-ui-20261204-195701/ 0183-0188 moves from a member overview to the selected loan or membership dues.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/ 0092.png labels the member, period-start year and as-of date and retains earlier arrears outside the year filter. artifacts/windows-ui-20261204-195405/ 0224-0231 preserves the chosen member balance date on reopening.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0092.png separates posted totals, unposted counts and earlier arrears above the table. artifacts/windows-ui-20261204-195405/ 0056.png tells the operator how to resolve Fee needed rows.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0092.png separates assessed, paid, outstanding and overdue. artifacts/windows-ui-20261204-195701/ 0183.png marks the yearly loan Not calculated and explains blank balances and excluded unposted interest.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/ 0092.png labels Period start year, Pending only and As of. artifacts/windows-ui-20261204-195405/ 0224-0225 changes the member balance date through its named input and refresh action.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/ 0061-0065 filters a year and opens its selected period without retyping a member or period. artifacts/windows-ui-20261204-195701/ 0184-0188 opens the selected loan and dues directly from the member overview.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0092.png warns about earlier unpaid and unposted periods despite a narrower year filter. artifacts/windows-ui-20261204-195701/ 0183.png prevents reading the yearly loan's original principal as a calculated current balance.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0058-0060 shows six periods, partial arrears and five unposted months after selecting the history date. artifacts/windows-ui-20261204-195701/ 0092.png updates totals for the selected year and still names earlier arrears.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/ 0092.png states reading history changes no records and provides Close. artifacts/windows-ui-20261204-195405/ 0226-0231 returns and reopens the same member balance date.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0092.png uses explicit period ranges and financial column names. artifacts/windows-ui-20261204-195701/ 0183.png uses INR and distinguishes Original from Principal and Interest.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/ 0018.png explains no loans and missing fee periods. artifacts/windows-ui-20261204-195405/ 0056.png identifies known estimates and missing policies with a specific administrator action.

## E evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0037.png separates Calculate charge and Post charge. artifacts/windows-ui-20261204-195701/ 0026.png places Record payment below the charge table and explains selecting a posted charge.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0035-0048 previews, explicitly posts, selects and pays. artifacts/windows-ui-20261204-195405/ 0045-0054 corrects an overpayment in the open payment form and settles it.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/ 0051.png shows member ID, name, exact period and remaining balance above the receipt fields. artifacts/windows-ui-20261204-195405/ 0031-0035 preserves the selected dues row after tab navigation.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0037.png says Preview only and gives period, due date and active days. artifacts/windows-ui-20261204-195405/ 0051.png states that Save records a receipt and corrections/reversals are unavailable.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0037.png keeps the preview outside the posted table. artifacts/windows-ui-20261204-195405/ 0051.png says remaining after all recorded payments INR 60, making the payment limit distinct from a historical balance.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/ 0051.png retains 60.01, the chosen date and finish-60 after overpayment; 0052-0054 changes only the amount. artifacts/windows-ui-20261204-195405/ 0146.png shows the impossible date and a concrete correction example.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/ 0047-0054 corrects only the amount in the same form. artifacts/windows-ui-20261204-195405/ 0147-0150 focuses the invalid date and saves with retained amount and reference after date correction.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0038-0040 repeats Post without a duplicate. artifacts/windows-ui-20261204-195405/ 0142-0150 blocks 31 February instead of saving the previous valid date and then saves one corrected receipt.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195405/ 0041-0042 reports the updated dated balance after a receipt later than the previously viewed date. artifacts/windows-ui-20261204-195405/ 0054 settles the charge after correcting only the amount.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/ 0051.png explains unavailable reversals before Save. artifacts/windows-ui-20261204-195701/ 0054-0055 confirms discarding a payment draft; artifacts/windows-ui-20261204-195405/ 0052-0054 preserves work for correction.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0037.png consistently distinguishes Calculate, Post and Record payment. artifacts/windows-ui-20261204-195405/ 0051.png labels payment INR, payment date and receipt/reference with an exact billing period.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/ 0026.png explains the no-charge state and missing policy. artifacts/windows-ui-20261204-195405/ 0051.png gives an overpayment error while retaining data; 0146.png gives an invalid-date correction example.

## F evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0094-0095 enters Loans and selects Record disbursed loan. artifacts/windows-ui-20261204-195701/ 0114-0119 opens details and the ledger for a selected reference.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0095-0108 records already-approved terms, then views them. artifacts/windows-ui-20261204-195701/ 0131-0143 creates a monthly loan and enables its policy separately; yearly terms remain register-only.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/ 0172.png pins member 0100 and Meera's name above the scrolling form and the loan reference in the review summary. artifacts/windows-ui-20261204-195405/ 0234-0243 preserves loan search and selection on return.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/ 0172.png shows a fixed summary of approved terms, including invalid date, and states terms cannot be edited. artifacts/windows-ui-20261204-195701/ 0119.png explains why yearly calculations are unavailable.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0119.png explicitly says original principal is not a calculated current balance. artifacts/windows-ui-20261204-195701/ 0183.png shows original amounts separately from calculated principal, interest and overdue.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/ 0172.png preserves the entered terms, highlights the invalid installment date and marks the review summary invalid. artifacts/windows-ui-20261204-195405/ 0167-0173 corrects duplicate reference and invalid date in place.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/ 0167-0173 retains approved terms through reference and date correction. artifacts/windows-ui-20261204-195405/ 0234-0243 preserves the reference search and selected loan after tab navigation.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0122-0126 rejects a duplicate reference. artifacts/windows-ui-20261204-195405/ 0171-0172 blocks an invalid optional installment date; artifacts/windows-ui-20261204-195701/ 0119.png disables unsupported calculation actions.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0106-0108 verifies saved reference, principal, approved rate and independent frequencies. artifacts/windows-ui-20261204-195405/ 0173-0175 returns from Save to the selected loan ledger with clear configuration guidance.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/ 0128-0134 uses Escape, declines discard to keep the loan draft, then explicitly discards it. artifacts/windows-ui-20261204-195405/ 0172.png warns saved terms cannot be edited.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195405/ 0172.png distinguishes repayment from interest-posting frequency and names approved annual rate, disbursement and first installment. artifacts/windows-ui-20261204-195701/ 0119.png consistently calls unsupported yearly terms register-only.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/ 0119.png tells the operator to ask the administrator and not alter approved terms to enable calculations. artifacts/windows-ui-20261204-195405/ 0175.png explains the staff restriction and eligibility conditions.

## G evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0157.png places Record loan payment prominently above the installment table. artifacts/windows-ui-20261204-195405/ 0209.png identifies the loan and member in its payment dialog.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0144-0162 records late, partial and extra-principal receipts sequentially from one ledger. artifacts/windows-ui-20261204-195405/ 0204-0213 corrects a rejected receipt date without reopening the form.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/ 0209.png pins STAFF-2, member 0100 and Meera's name. artifacts/windows-ui-20261204-195405/ 0093.png advances the displayed balance date to the saved settlement date.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/ 0209.png states the closed-through date, oldest-installment allocation, interest-before-principal order, extra principal rule and unavailable corrections before saving.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0157.png separates principal, posted unpaid interest and overdue installments and says overdue is part of debt. artifacts/windows-ui-20261204-195405/ 0093.png reports receipt interest, principal and extra principal separately.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/ 0209.png retains the amount 50 and reference date-corrected after rejection and focuses the receipt date. artifacts/windows-ui-20261204-195405/ 0085-0093 corrects an excess settlement amount in the same form.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/ 0144-0162 enters successive receipts without reselecting the member or loan. artifacts/windows-ui-20261204-195405/ 0210-0213 corrects only the date and saves exactly one receipt.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0169-0173 rejects a receipt in a closed month. artifacts/windows-ui-20261204-195405/ 0209-0213 keeps the invalid date visible and requires correction before one receipt is saved.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195405/ 0093.png explicitly names the recorded INR 1000, date, allocation and zero balance. artifacts/windows-ui-20261204-195701/ 0154-0157 shows the partial installment still open after INR 500.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/ 0209.png states corrections and reversals are unavailable. artifacts/windows-ui-20261204-195701/ 0174-0175 confirms discarding the rejected draft; artifacts/windows-ui-20261204-195405/ 0211-0213 allows in-place date correction instead.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0157.png and artifacts/windows-ui-20261204-195405/ 0209.png consistently use receipt, installment, principal, posted interest and INR. The dialog's date warning uses an explicit closed-through date.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/ 0085-0096 covers excess settlement rejection and a settled zero-rate loan. artifacts/windows-ui-20261204-195701/ 0119.png blocks register-only payments with an explanation; artifacts/windows-ui-20261204-195405/ 0175.png explains staff configuration restrictions.

## H evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0157.png puts Post monthly interest beside Record loan payment. artifacts/windows-ui-20261204-195701/ 0163-0165 opens a separate month-close form.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0158-0168 enters the March receipt before explicitly closing March. artifacts/windows-ui-20261204-195701/ 0165.png instructs the operator to enter all receipts through the month first.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/ 0165.png names monthly-1, 0012 and Asha above the closing date and shows the prior closed-through date. artifacts/windows-ui-20261204-195701/ 0168.png shows the new closed-through date in the same ledger.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0165.png explains that closing includes earlier months, blocks later backdated receipts and cannot be reversed, before the Post interest button.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/ 0168.png separates posted unpaid interest from principal and overdue installments, states unposted interest is excluded and shows installments separately.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/ 0165.png uses one clearly labeled Close through month end field and an explicit Post interest action. artifacts/windows-ui-20261204-195701/ 0164-0165 enters 31 March before posting.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/ 0196-0203 repeats the same month close without reselecting the loan or duplicating history. artifacts/windows-ui-20261204-195701/ 0157.png documents automatic posting of earlier completed months by later receipts.

8. Error prevention, 9. artifacts/windows-ui-20261204-195405/ 0200-0203 preserves eight history rows after repeated close. artifacts/windows-ui-20261204-195701/ 0170-0173 rejects a receipt in the closed month and retains the history.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/ 0168.png shows Interest closed through 31 Mar 2026 and the updated posted balances. artifacts/windows-ui-20261204-195405/ 0203 confirms repeating the close leaves history unchanged.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/ 0165.png provides Cancel and warns that reopening/reversing is unavailable before posting. This scores the visible pre-commit control and consequence explanation; an edited close cancellation was not exercised.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0165.png and 0168.png use close through, posted interest and installments consistently. The explicit closed-through date distinguishes a committed close from an as-of view.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/ 0119.png explains and disables interest posting for register-only yearly loans. artifacts/windows-ui-20261204-195405/ 0093-0096 covers the settled zero-rate ledger; artifacts/windows-ui-20261204-195405/ 0209.png explains the closed-month exception.

## I evidence by criterion

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/ 0202.png shows Backup and export as a main tab with separate Back up now, Export all to Excel and Restore a backup sections. artifacts/windows-ui-20261204-195701/ 0283.png offers startup recovery when the ledger cannot open.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/ 0200-0205 follows backup/export to native Save and completion. artifacts/windows-ui-20261204-195701/ 0259-0268 follows selection, explicit restore confirmation and return to sign-in.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/ 0202.png preserves a dated last-backup path. artifacts/windows-ui-20261204-195701/ 0260.png names the selected backup path in the replacement confirmation and explains credentials from that backup.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/ 0202.png explains complete backups include records, accounts and settings, while Excel is for reading/sharing. artifacts/windows-ui-20261204-195701/ 0260.png explains replacement and keeping a safety copy before confirmation.

5. Financial clarity, N/A. N/A: backup/export/restore has no financial-entry or balance-calculation form. artifacts/windows-ui-20261204-195701/ 0200-0218 and 0259-0290 concern files, record preservation and recovery, not amount interpretation.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/ 0201-0205 uses native Save dialogs. artifacts/windows-ui-20261204-195701/ 0208.png gives the exact recovery action for an existing filename; 0209-0215 saves under a different name in the reopened dialog.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/ 0206-0215 recovers from existing names by returning to the same Save flow. artifacts/windows-ui-20261204-195701/ 0216-0218 cancels without another form or database action. Full keyboard traversal of native dialogs was not tested.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/ 0208.png protects an existing file and asks for a different name. artifacts/windows-ui-20261204-195701/ 0260.png defaults focus to No; 0261 rejects corrupt input and 0264 cancels restore without replacing records.

9. Feedback and completion, 8. artifacts/windows-ui-20261204-195701/ 0261.png reports a rejected corrupt backup but says 'If the backup was rejected, the current ledger is unchanged.' The completed failure leaves record safety conditional rather than stating the observed outcome. artifacts/windows-ui-20261204-195701/ 0202.png otherwise gives a dated path and success message. Obstacle: The corrupt-restore result leaves whether the current ledger changed conditional, although this attempt was rejected and preserved the records. Improvement: For a rejected backup, state 'This backup was rejected. Your current ledger is unchanged. Choose another valid backup.' Keep a different message for a failure whose preservation outcome is unknown.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/ 0260.png warns about replacement, restored credentials and retaining a copy. artifacts/windows-ui-20261204-195701/ 0263-0272 covers cancellation, valid restore and the previous database; 0283-0290 preserves the damaged file during startup recovery.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/ 0202.png distinguishes backup from export and describes restoration in plain terms. artifacts/windows-ui-20261204-195701/ 0208.png uses the same new-filename instruction for the backup/export collisions in 0206-0215.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/ 0261.png gives another-valid-backup as the recovery step. artifacts/windows-ui-20261204-195701/ 0283.png explains the damaged/unsupported database and offers recovery with a safety copy; artifacts/windows-ui-20261204-195405/ 0113 and artifacts/windows-ui-20261204-195701/ 0245 explain staff restore restriction.
