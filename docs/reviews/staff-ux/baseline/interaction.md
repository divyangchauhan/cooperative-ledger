# Baseline interaction and accessibility review

Independent review of main e10e39a. I read the review brief, repository instructions, README, CONTEXT, accepted desktop ADR and foundation spec. I did not inspect other reviewers' files or scores. I did not control the desktop or change application code.

The implementation provides clear task names and useful safeguards. It does not meet the review target. The most serious interaction problem is receipt completion after inspecting an earlier balance date. The saved receipt is absent from the visible totals without an explanation. Loan payment and month-close forms also omit the identity needed to verify the target before committing.

## Evidence and limits

C means `artifacts/windows-ui-20261204-190222/actions.txt`. S means `artifacts/windows-ui-20261204-190523/actions.txt`. Numbered references identify the matching action, accessibility snapshot and screenshot in those folders. The JSON uses these same prefixes. I inspected screenshots including C 0053, 0091, 0168, 0177 and 0219, and S 0034, 0041, 0064, 0089 and 0092. Other findings cite recorded transitions and accessibility snapshots.

The parent verified a self-contained win-x64 executable from main, .NET SDK 10.0.404, on Windows 11 Home Single Language 10.0.26300, 64-bit. Desktop DLL SHA256 is B75C45AE7487F66C761BD70447D76373752CA581CC8178294AB827D7C9D8E9F7. x86 and Windows 10 were not run in this task.

These are judgments of captured Windows interaction, not observations of staff performing natural work. Driver timings do not measure hesitation. UI Automation invocation does not establish practical keyboard-only operation. Core C 0185 demonstrates native Enter opening member details and choice actions demonstrate selected options. Full Tab/Shift+Tab traversal, initial focus, focus return, keyboard-only save/cancel, screen-reader announcements, high contrast and magnification remain untested. Scores for efficiency concern the observed action sequence and exposed controls only.

The planned invalid-date scenarios are not in the supplemental action log. Staff loan-policy activation rejection, duplicate loan-reference correction without cancelling, member search retention after navigating away and back, and register-only interest-closing behavior are not established by these captures. Repeating explicit interest closure was described in UI but not exercised in the reviewed action sequence. These gaps do not pass acceptance.

## Scores

Criterion numbers follow the brief. Detailed evidence, obstacles and improvements for all 108 cells are in `interaction.json`. N/A applies only to financial clarity in account administration, member entry and backup operations. Member financial overview is scored under D.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 8 | 8 | 7 | N/A | 8 | 8 | 8 | 7 | 7 | 9 | 6 |
| B | 9 | 8 | 6 | 9 | N/A | 9 | 7 | 9 | 8 | 9 | 8 | 9 |
| C | 9 | 9 | 8 | 8 | 9 | 8 | 8 | 9 | 8 | 8 | 7 | 7 |
| D | 9 | 9 | 8 | 9 | 9 | 8 | 8 | 9 | 9 | 9 | 8 | 9 |
| E | 9 | 8 | 7 | 6 | 6 | 9 | 7 | 7 | 5 | 9 | 8 | 8 |
| F | 9 | 8 | 8 | 8 | 9 | 8 | 8 | 9 | 8 | 8 | 8 | 7 |
| G | 9 | 7 | 5 | 6 | 6 | 8 | 7 | 5 | 5 | 8 | 8 | 7 |
| H | 9 | 9 | 5 | 7 | 9 | 8 | 8 | 5 | 9 | 7 | 8 | 7 |
| I | 9 | 8 | 9 | 9 | N/A | 8 | 8 | 9 | 8 | 9 | 9 | 7 |

## Wrong-financial-entry blockers

1. E, dues receipt completion. S 0036-0041 saves INR 40 dated 1 February 2026 against INR 100 dues. The screen remains at 31 January 2026 and shows Paid 0 and Outstanding 100. The success line says only that payment was recorded and any remaining balance stays open. The date is technically visible, but nothing explains that this receipt is excluded. The operator can read the unchanged amount as still collectible or think the save failed. Show the receipt amount/date and resulting remaining balance. Either advance the visible date through the receipt or explain the historical exclusion with an immediate updated-balance action.

2. G, loan receipt completion. S 0078-0089 views 1 January 2026 then saves a full INR 1,000 settlement dated 1 February. The screen reports INR 1,000 principal paid while its headline still shows INR 1,000 principal outstanding and the installment table is empty. Only S 0090-0092 changes the date and reveals zero principal. Make the resulting balance and its date visible on save. A success message should not require the operator to repair the display date to verify completion.

3. G and H, target verification at commitment. C 0168 and S 0081 show a loan-payment form containing allocation guidance, receipt date, amount and reference, but no loan reference, Member ID or member name. C 0160 has the same omission in the month-close form. Multiple loans are explicitly present in C 0177. Repeat the target identity inside each dialog. For closing, also show the current closed-through date and the date being closed. These observations establish a missing safeguard, not an observed misposted transaction.

## Workflow observations

A. Setup gives a useful next step to add staff under Accounts. Wrong credentials are rejected and password changes sign out the operator. Recovery instructions appear after sign-in under Accounts, but S 0101 and C 0219 offer no administrator-reset guidance to someone who cannot sign in. The sign-in error is at the bottom of a tall window, away from the fields. Staff creation and reset reuse the same password fields and leave the target in a separate grid. A targeted reset form would reduce ambiguity.

B. The short member form explains leading zeros, rejects duplicates and warns before discarding unsaved member input. Native Enter and double-click both open details. S 0058-0064 is a concrete loss of working context. After searching Meera and saving the edit, the search is blank and the row is unselected. Preserve the query and edited row. The search field also needs a visible label stating Member ID or name.

C. Missing-policy handling is unusually clear once a member exists. C 0026 and S 0107 state the necessary effective date and distinguish administrator setup from staff access. The no-member case is weaker. S 0008 asks staff to select a member when none exists and gives no creation route. FullPeriod and some billing terms read like code choices. Use plain labels while keeping the inclusive-date and historical-charge explanations.

D. History separates estimates from posted totals and warns about earlier arrears outside the selected year. The member overview distinguishes original principal, posted balances and register-only loans. These are useful safeguards. Dates differ between comparable windows, and internal policy identifiers are visible. More seriously for accessibility, C 0091 exposes a DataItem name containing nested objects, GUIDs and calculation JSON. Give each row a short business description. A real screen-reader pass is still required before claiming usable table navigation.

E. The dues payment form repeats member identity and billing period. Overpayment keeps entered values and S 0050-0053 corrects and settles within the same form. Duplicate charge posting preserves the charge. The post-save historical-balance defect described above prevents acceptance despite those strengths.

F. The loan form identifies the member and explains fixed approved terms. Duplicate reference rejection stays in the form and cancellation leaves the register unchanged. Creation, selection, ledger opening and policy activation form a longer sequence than necessary. Select the saved loan and provide a direct next action. The empty loan register needs an Add a member first explanation. Eligibility guidance should sit beside the related repayment and posting choices.

G. The form keeps invalid amount input, and correcting INR 1,001 to INR 1,000 succeeds. Closed-month receipts are rejected with a reason. But that reason gives a general date-order rule instead of the exact earliest permissible date. Show the current closed-through and latest receipt dates before saving. The invalid-total error mentions unposted settlement interest even in the zero-rate case. Tailor the message to the actual permitted amount. Explicitly label settled loans.

H. The ledger explains automatic earlier-month posting and distinguishes principal, unpaid interest and overdue installments. The close form says to enter receipts first, but it does not repeat that backdated corrections are unavailable. It also asks for a full date for a monthly task. Use a month choice with the exact resulting month-end date and state the irreversible consequence beside commitment. This is a warning improvement, not a request to add reversal rules.

I. Backup/export separation, overwrite prevention, corrupt-file rejection, restore cancellation and prior-copy retention are demonstrated. Existing filename rejection happens after the native dialog closes, forcing the operator to reopen it to rename. Preserve the chosen folder and name for correction. Corrupt restore should say the current ledger remains unchanged and offer another file. The staff view silently removes restore, so staff cannot discover that an administrator can perform it.

## Accessibility follow-up

The snapshots expose names for many form controls and tables. Visible focus outlines appear on buttons and choices in the captured states. Neither fact proves correct focus movement or announcements.

Before accepting practical keyboard and screen-reader usability, run complete first-use, member-search, rejected-payment correction and restore-cancel journeys without a pointer. Record Tab order, initial focus, error focus, modal focus containment and return to the originating control. Then repeat with a screen reader, especially financial row names, date pickers, disabled-action reasons and status updates. Retain these as separate evidence rather than inferring them from automation pass counts.
