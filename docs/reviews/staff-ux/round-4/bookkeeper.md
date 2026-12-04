# Round 4 bookkeeper assessment

I reviewed the frozen evidence as an experienced society bookkeeper. One financial presentation issue remains. Posting an August 2025 charge while viewing December 2024 leaves the new outstanding amount beneath the old balance-date heading. I would not use that screen to answer a historical balance query without checking each period.

The other observed tasks are clear enough for the stated scope. Receipt forms identify the member and loan or period before saving. Partial receipts leave a visible remainder. Loan completion reports actual interest and principal allocation, including extra principal. Missing policies and register-only loans explain why calculations are unavailable.

## Evidence and limits

Core evidence is `artifacts/windows-ui-20261204-195701/actions.txt` and its numbered PNG/TXT captures, with `artifacts/ux-round-4/ui.log`. Supplemental evidence is `artifacts/windows-ui-20261204-195405/actions.txt` and its numbered PNG/TXT captures, with `artifacts/ux-round-4/journeys.log`. I read ordered actions and inspected actual screenshots. The core run completed before I submitted scores. I did not read previous rounds, other reviewers or aggregates, control the desktop, or change product code.

The supplied Desktop DLL SHA256 is `5F5824407FE199564AC2DD7E948A2F2E252E8165AEE3B81040A9262543B2DCAE`. I independently checked that hash on the frozen artifact. Both supplied runs used the win-x64 executable in `artifacts/ux-round-4/app`. The coordinator verified PE machine 0x8664. The host was Windows 11 Home Single Language x64, build 26300. This assessment makes no Windows 10 or 32-bit Windows claim.

The driver used native injected keyboard input for sign-in, search-result selection, Enter and Escape. Those observations do not establish physical-keyboard or screen-reader usability. Script timestamps do not measure human completion time or hesitation. Screen-reader operation, physical society hardware, power loss and USB removal remain not tested. The XLSX file was created, but workbook visual usability and financial reconciliation are not scored here.

Some captures failed, including core 0062, 0284 and 0285, and supplemental 0226. I did not infer the appearance of missing recovery confirmation/completion screens. Core 0283 and 0289 show the startup recovery prompt and resulting signed-in register; the ordered log records the recovery sequence and preservation checks. Interest-close Cancel is visible, but actual cancellation of that form is not tested. Scores cover the evidence named in each cell, not every possible failure case.

I used the approved membership and monthly-loan specifications to interpret financial labels and the worked example. I did not invent a yearly calculation rule, propose reversals, or require a payment-allocation preview.

## Wrong-financial-entry blockers

No demonstrated wrong-financial-entry blocker remains in the supplied sequences. The invalid typed date remains visible, blocks Save and keeps the other receipt fields. Duplicate member and loan references, excess receipts and closed-month receipts are rejected. This conclusion is limited to the observed scenarios.

The dated-balance issue is a financial presentation obstacle. Core steps 0085 through 0088 show the new 15 Aug 2025 charge as INR 7,320 outstanding while both the grid caption and balance input remain 31 Dec 2024. The row's own period and due date are visible, so the evidence does not show a receipt posted to the wrong period. It does show an avoidable contradiction in what the balance date means. Workflow E, criterion 5 scores 8.

Advance the balance date after this posting and explain the new date, or separate later-period charges from the dated balance. This can be fixed without changing assessed amounts or payment rules.

## Scores

There are 108 cells. Of these, 106 are scored and two are justified N/A for financial clarity in account and file-operation tasks. One cell scores 8. The other 105 scored cells score 9. No overall average is used. This independent review does not establish the council median or acceptance.

| Workflow | Criteria 1 through 12 |
| --- | --- |
| A | 9, 9, 9, 9, N/A, 9, 9, 9, 9, 9, 9, 9 |
| B | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| C | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| D | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| E | 9, 9, 9, 9, 8, 9, 9, 9, 9, 9, 9, 9 |
| F | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| G | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| H | 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 |
| I | 9, 9, 9, 9, N/A, 9, 9, 9, 9, 9, 9, 9 |

## Cell evidence

The detailed entries below use the same 108 cells as `bookkeeper.json`. Criterion numbers follow the shared brief.

### Workflow A

1. Discoverability, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0001, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0193-0198, corresponding numbered PNG/TXT. First-run form states society, administrator and eight-character password requirements; Accounts creates a separate staff login.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0219-0240, corresponding numbered PNG/TXT. Select operator, reset password, sign out, reject old password, sign in with new credentials, and change own password follow the intended account task.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0224-0225, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0121, corresponding numbered PNG/TXT. Reset dialog identifies operator; completion retains the selected staff row; signed-in header names operator and Staff.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0224, corresponding numbered PNG/TXT. Recovery guidance is present before sign-in. Reset explains sign-out and handing the new password to the operator before Save.

5. Financial clarity, N/A. artifacts/windows-ui-20261204-195405/actions.txt steps 0001, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0237, corresponding numbered PNG/TXT. N/A. Account setup and password operations display no assessed, paid, principal or interest amounts.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0117-0121, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0224, corresponding numbered PNG/TXT. Current/new/confirmation password labels are distinct. Wrong current password preserves the new entries and permits correction.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0120-0121, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0224-0225, corresponding numbered PNG/TXT. Native injected Tab and Enter sign in; selected staff identity carries into reset without retyping the username.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0230, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0237, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0117, corresponding numbered PNG/TXT. Old password rejection, staff-only Accounts screen and wrong-current-password error prevent the observed unauthorized account operations.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0225, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0240, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0276, corresponding numbered PNG/TXT. Creation and reset have explicit completion text; own-password change asks for new-password sign-in; restored staff credentials reach the register.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0117-0121, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0224, corresponding numbered PNG/TXT. Password error leaves the form open for correction; reset explains its sign-out consequence and offers Cancel before saving.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0224, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0237, corresponding numbered PNG/TXT. Local account, staff and administrator wording distinguishes daily work, own-password change and administrator reset.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0001, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0273-0276, corresponding numbered PNG/TXT. Setup explains the first administrator, sign-in gives the staff recovery route and administrator limitation, and restored credentials successfully reopen records.

### Workflow B

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0015, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0124, corresponding numbered PNG/TXT. Members has Search, View details, Edit selected and New member. The register advertises double-click and Enter.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0007-0024, corresponding numbered PNG/TXT. Create ID 0012, reject a duplicate, cancel that draft, search asha, edit the selected name and save without leaving Members.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0220-0231, corresponding numbered PNG/TXT. With a second member present, Meera search and selected row survive navigation; reopened details retain 2 March 2026.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0018, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0015, corresponding numbered PNG/TXT. Register shows ID, name and joining date; no-history detail names the member and explains unposted periods and missing fees.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0018, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0231, corresponding numbered PNG/TXT. Member detail separates assessed, paid, outstanding and overdue, then separates loan principal and posted interest; unposted estimates are excluded.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0015, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0062-0066, corresponding numbered PNG/TXT. Leading zeros are explicitly supported; duplicate rejection keeps the form; editing updates the name while retaining search and selection.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0123-0126, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0179, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0191, corresponding numbered PNG/TXT. Injected Down selects the search result, Enter opens it and Escape returns. Core also records double-click and Enter opening details.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0015, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0124-0125, corresponding numbered PNG/TXT. Duplicate ID error focuses the ID while retaining entered name; selected Meera row opens detail for ID 0100.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0024, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0065-0066, corresponding numbered PNG/TXT. Edited name appears in the selected register row while the search stays usable.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0016-0019, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0125-0126, corresponding numbered PNG/TXT. Cancelling the duplicate draft prompts before discard; Escape closes member detail and returns to the selected result.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0015, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0229, corresponding numbered PNG/TXT. Member ID, full name and joining date keep the same meaning in form and register; dates and leading zeros remain readable.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0018, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0008, corresponding numbered PNG/TXT. No posted history is explained as zero posted dues with unposted periods, and an empty dues register directs staff to create a member.

### Workflow C

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0026, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0033, corresponding numbered PNG/TXT. Missing fee guidance names Add fee policy; Membership dates is beside member and period.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0025-0037, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0067-0088, corresponding numbered PNG/TXT. Missing setup leads to dated fee entry, then calculation. Membership dates and frequency can be set before subsequent posting.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0071, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0088, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0111, corresponding numbered PNG/TXT. Membership dialog and dues screen retain member ID and name; current billing basis and period are visible after saving.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0033, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0071, corresponding numbered PNG/TXT. Fee form explains effective dates, unchanged posted charges, inclusive proration and due-day clamping; membership form explains calendar and anniversary periods.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0037, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0088, corresponding numbered PNG/TXT. Proration explicitly shows 16 of 31 days and INR 160; later policy and membership changes leave the older INR 160 and INR 310 assessments visible.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0033, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0071, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0155, corresponding numbered PNG/TXT. Monthly/yearly INR fields, calendar due day and billing basis are labeled; invalid membership start preserves the form and identifies joining-date limit.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0033-0037, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0071-0075, corresponding numbered PNG/TXT. Saving policy returns to the same member for calculation; saving membership returns directly to posting the selected period without repeated identity entry.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0026-0027, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0111, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0155, corresponding numbered PNG/TXT. Unavailable historical policy disables calculation/posting; staff receives administrator guidance; start before joining is rejected with the correct date.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0034, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0072, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0088, corresponding numbered PNG/TXT. Saved membership description changes to the selected frequency/basis; generated rows show the effective yearly fee while older assessments remain visible.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0033, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0071, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0182-0186, corresponding numbered PNG/TXT. Forms warn that saved fees and posted assessments stay unchanged; cancelling an edited fee policy asks before discard and leaves history unchanged.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0033, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0071, corresponding numbered PNG/TXT. Monthly, yearly, calendar and anniversary wording is explained using dates; both forms consistently use Save and Cancel.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0008, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0111, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0026, corresponding numbered PNG/TXT. No-member screen supplies the Members next step; missing historical fee supplies its required effective date and administrator role.

### Workflow D

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Year and past dues has year and pending filters; member overview has separate dues and loans tabs with opening commands.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0056-0065, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183-0188, corresponding numbered PNG/TXT. History opens the chosen posted period for receipt entry; member overview opens the selected loan or that member's dues directly.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0231, corresponding numbered PNG/TXT. 2025 filter retains earlier arrears in its summary; member detail reopening preserves the chosen 2 March balance date.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0056, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Posted unpaid counts and totals precede rows; missing fees have a next step; multiple-loan overview distinguishes the uncalculated loan.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Posted and estimated totals are separate; earlier INR 410 arrears stay visible with year filtering; principal INR 81,914.86 and interest INR 899.78 exclude register-only balances.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0231, corresponding numbered PNG/TXT. Period start year and As of labels make filters specific; readable date rows and INR columns support checking a member's account.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0063-0065, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0231, corresponding numbered PNG/TXT. Opening a history row carries its period into receipt entry; retained detail date avoids repeating the historical review setup.

8. Error prevention, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0056, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Missing policy rows have blank amounts rather than zero debt; uncalculated loan cells remain blank and are explained before the operator acts.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0231, corresponding numbered PNG/TXT. Changing the year updates visible rows and earlier-year summary; reopening detail shows the retained date and matching posted dues.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0093, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0125-0126, corresponding numbered PNG/TXT. History explicitly says reading changes no records, offers Close and returns to work; Escape closes member detail.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0059, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Part paid, Not posted and Not calculated distinguish business states; dates and INR headings keep their meaning across both overviews.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0018, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0056, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Empty loans, missing historical fees and a register-only loan all have explanations rather than misleading zero calculated balances.

### Workflow E

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0037, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0040, corresponding numbered PNG/TXT. Calculate charge, Post charge and Record payment are visible beside member and period; post completion identifies the next payment action.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0035-0048, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0045-0054, corresponding numbered PNG/TXT. Calculate, explicitly post, select the charge and save a partial receipt; overpayment can be corrected in the same form to settle it.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0031-0042, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0063-0065, corresponding numbered PNG/TXT. Selected charge survives leaving dues; history carries the chosen period into payment; receipt header names member and period.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0037, corresponding numbered PNG/TXT. Receipt form gives remaining balance and warns about irreversible recording; calculation shows dates, due date, amount and inclusive active days.

5. Financial clarity, 8. artifacts/windows-ui-20261204-195701/actions.txt steps 0085-0088, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0041, corresponding numbered PNG/TXT. After posting the 15 Aug 2025 charge, the grid still says balances as of 31 Dec 2024 while showing INR 7,320 outstanding. By contrast, saved receipts advance the displayed date. Obstacle: A charge due 15 Aug 2025 appears as INR 7,320 outstanding beneath 'Posted charges in INR as of 31 Dec 2024'. An operator checking the dated balance must reconcile that contradiction manually. Improvement: After posting a charge beyond the viewed balance date, advance the displayed date to include the posted period and state that change in completion feedback. Alternatively retain the date and clearly separate later-period charges from the dated balances. Preserve approved assessment and payment rules.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0146-0150, corresponding numbered PNG/TXT. Overpayment and impossible-date errors retain amount/date/reference; correction focuses the offending field and permits saving only the repaired value.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0034-0042, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0047-0054, corresponding numbered PNG/TXT. Retained selected charge avoids reselection after navigation; correcting only INR 60.01 to INR 60 completes the same payment form.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0038-0040, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0144-0150, corresponding numbered PNG/TXT. Repeat posting leaves one charge; excess receipt and 31 February cannot save; correcting the date retains the other fields.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0040, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0041, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0054, corresponding numbered PNG/TXT. Post feedback names amount and due date; payment completion gives receipt amount, date, member, period and dated remainder, then shows the settled row.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0054-0055, corresponding numbered PNG/TXT. Receipt form warns that corrections/reversals are unavailable and identifies fields to check; Cancel requires confirming discard of an edited payment.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0037, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0040, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT. Calculate is labeled preview-only; Post adds to the ledger; Save payment records the receipt. INR labels and period dates remain explicit.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0026, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0051, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0146, corresponding numbered PNG/TXT. Missing fees block posting with setup guidance; excess amount and impossible date errors explain the correction without discarding entry.

### Workflow F

1. Discoverability, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0010, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0243, corresponding numbered PNG/TXT. Loans exposes Record disbursed loan, Search loans, Open loan ledger and View loan details with their purposes.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0095-0108, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0131-0143, corresponding numbered PNG/TXT. Operator copies approved disbursement terms, saves, selects the loan and opens its ledger; administrator enables supported monthly policy separately.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0243, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0183, corresponding numbered PNG/TXT. Loan search and selection survive leaving and returning; form pins the member identity; overview shows both references for the member.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0116, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0119, corresponding numbered PNG/TXT. Pinned review summary presents approved terms and warns they cannot be edited; yearly loan explains its register-only limitation.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0116, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0119, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0243, corresponding numbered PNG/TXT. Original principal is labeled separately from calculated current balance; yearly loan never presents unsupported current debt as zero.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0168-0173, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0105, corresponding numbered PNG/TXT. Duplicate reference and invalid optional date retain approved fields; summary marks invalid date instead of repeating the old valid value.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0168-0173, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0243, corresponding numbered PNG/TXT. Duplicate-reference correction needs only reference change; search and selected loan return after navigation. Review summary and Save stay visible while form scrolls.

8. Error prevention, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0168, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0172, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0119, corresponding numbered PNG/TXT. Duplicate reference and impossible first due date cannot save; ineligible yearly policy is disabled with instruction not to change agreement terms.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0106-0108, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0116, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0175, corresponding numbered PNG/TXT. Saved reference, original principal, annual rate and dates appear in details; unconfigured staff ledger explicitly states why payments are unavailable.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0130-0134, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0127-0129, corresponding numbered PNG/TXT. Escape on edited form asks before discard; No retains keep-this-draft; confirmed cancellation leaves the register unchanged.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0105, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0116, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0243, corresponding numbered PNG/TXT. Approved annual rate, original principal and separate repayment/interest frequencies retain the same terms from entry to stored details.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0010, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0175, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0119, corresponding numbered PNG/TXT. Empty register directs staff to Members; eligible unconfigured loan points to administrator; yearly loan explains unsupported calculations without suggesting invented terms.

### Workflow G

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0143, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0083, corresponding numbered PNG/TXT. Loan ledger prominently exposes Record loan payment; dialog begins with loan reference, member ID and name.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0144-0163, corresponding numbered PNG/TXT. Late INR 5,000, partial INR 500 and INR 14,500 receipt follow date order on the same ledger with no unrelated navigation.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0083, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0163, corresponding numbered PNG/TXT. Loan and member identity remain visible through entry and error; successful later receipt updates balance date to 15 March.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0083, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209, corresponding numbered PNG/TXT. Before Save, text states oldest installment allocation, interest before principal, extra principal treatment and closed-through date.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0157, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0163, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0092, corresponding numbered PNG/TXT. Partial receipt leaves INR 395.68 posted interest and INR 4,500 installment remainder; INR 14,500 completion reports INR 10,000 extra principal; settlement shows zero principal.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0089, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209-0213, corresponding numbered PNG/TXT. Excess settlement retains date/reference and selects amount; closed-month failure retains amount/reference and focuses the date for correction.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0148-0153, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209-0213, corresponding numbered PNG/TXT. Next payment opens from the same ledger; correcting only the rejected date saves the retained amount/reference once.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0173, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0089, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209, corresponding numbered PNG/TXT. Closed-month receipt and settlement exceeding principal are rejected; named member/loan and closed-through date remain available during correction.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0154, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0163, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0092, corresponding numbered PNG/TXT. Completion names actual interest/principal allocation and extra principal, explicitly says balances include the receipt, and displays dated updated figures.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0083, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0174-0175, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209-0213, corresponding numbered PNG/TXT. Receipt form warns corrections are unavailable; edited cancellation prompts before discard; a rejected receipt can be corrected without restarting.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0083, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0157, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0163, corresponding numbered PNG/TXT. Receipt date, payment INR, principal, posted unpaid interest and overdue installments have consistent meanings; overdue is expressly not an extra charge.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0089, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0209, corresponding numbered PNG/TXT. Zero-rate overpayment tells staff to reduce the amount; settlement yields zero principal; closed-month failure explains unsupported backdated correction.

### Workflow H

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0143, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT. Post monthly interest is adjacent to the receipt action; its dialog asks which month end to close.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0144-0168, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT. Ledger tells staff to enter receipts oldest first; explicit March close follows those receipts and creates the next posted installment.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0168, corresponding numbered PNG/TXT. Close dialog retains loan/member identity and prior closed-through date; resulting ledger names 31 March closure with an explicit balance date.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0168, corresponding numbered PNG/TXT. Before Post, text says enter all receipts first and warns that closed months cannot reopen; afterward the ledger names the closed-through date.

5. Financial clarity, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0157, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0168, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0203, corresponding numbered PNG/TXT. Principal stays INR 81,914.86 after March interest; posted interest is INR 899.78; installment assessment, payment and remainder remain separate.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0164-0165, corresponding numbered PNG/TXT. A single labeled month-end field and Post interest/Cancel actions keep this form focused on the close date.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0196-0203, corresponding numbered PNG/TXT. Repeated February close uses the same ledger and date field and returns the same posted installment history without duplicate rows.

8. Error prevention, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0202-0203, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0173, corresponding numbered PNG/TXT. Close warning describes receipt ordering; repeated close preserves history and a later attempt to enter a receipt in the closed month fails.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0203, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0168, corresponding numbered PNG/TXT. Completion explicitly reports the posted-through month and states balances include it; April installment and posted March interest are visible.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0173, corresponding numbered PNG/TXT. Before commitment, dialog explains no reopening/reversal and provides Cancel. Closed-month rejection enforces that stated consequence. Actual close-form cancellation was not exercised.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0198, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0168, corresponding numbered PNG/TXT. Post monthly interest, Close through month end and Interest closed through consistently distinguish the posting action from receipt entry.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0119, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0092, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0096, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0175, corresponding numbered PNG/TXT. Register-only and unconfigured loans disable financial actions with reasons; settled zero-rate loan shows zero principal, interest and overdue amounts.

### Workflow I

1. Discoverability, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0202, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0113, corresponding numbered PNG/TXT. Backup and export groups Back up now, Export all to Excel and administrator restore with separate descriptions.

2. Natural task sequence, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0200-0205, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0259-0276, corresponding numbered PNG/TXT. Native save dialogs lead to completion; restore asks for file and confirmation, reports prior copy, signs out and accepts restored credentials.

3. Navigation and context, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0201, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0204, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0263, corresponding numbered PNG/TXT. Native dialogs show destination/type; restore confirmation names the exact chosen backup file before replacement.

4. Information at the right time, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0202, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0263, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0267, corresponding numbered PNG/TXT. Screen distinguishes off-computer backup from reading/sharing export; restore states replacement, retained safety copy and restored-account sign-in.

5. Financial clarity, N/A. artifacts/windows-ui-20261204-195701/actions.txt steps 0202, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0204, corresponding numbered PNG/TXT. N/A. Backup/export commands do not present member financial balances. Workbook financial contents are outside this screenshot-based UX criterion.

6. Forms and data entry, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0201, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0204, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0208, corresponding numbered PNG/TXT. Native filename and file-type fields distinguish SQLite backup and XLSX export; collision dialog supplies the exact filename/folder correction.

7. Efficiency for repeated work, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0206-0215, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0216-0218, corresponding numbered PNG/TXT. Filename collision can be corrected within the same native dialog; cancellation returns to the existing backup page and preserves last successful backup.

8. Error prevention, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0208, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0260-0264, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195405/actions.txt steps 0113, corresponding numbered PNG/TXT. Existing files cannot be overwritten, corrupt restore fails without replacement, No cancels restore, and staff receives administrator restriction guidance.

9. Feedback and completion, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0202, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0261, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0267, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0276, corresponding numbered PNG/TXT. Last-backup time/path, corrupt-file explanation, prior-copy completion path and restored-account sign-in establish the observed outcomes.

10. Recovery and user control, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0216-0218, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0263-0267, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0283-0290, corresponding numbered PNG/TXT. Native cancellation and restore No return safely; accepted restore identifies the prior copy; startup recovery offers a backup route and preserves the damaged file per ordered run evidence.

11. Consistency and language, 9. artifacts/windows-ui-20261204-195701/actions.txt steps 0202, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0204, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0263, corresponding numbered PNG/TXT. Complete backup, Excel export and Restore keep distinct descriptions and filenames; the restore warning consistently describes replacing the ledger.

12. First use and exceptions, 9. artifacts/windows-ui-20261204-195405/actions.txt steps 0113, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0208, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0261, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0283, corresponding numbered PNG/TXT; artifacts/windows-ui-20261204-195701/actions.txt steps 0289, corresponding numbered PNG/TXT. No-backup state has Back up now; staff gets administrator route; filename/corrupt failures offer corrections; startup damaged-file prompt leads back to restored login.
