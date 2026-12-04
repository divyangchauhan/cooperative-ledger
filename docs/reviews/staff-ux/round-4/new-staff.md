# New staff operator review, round 4

I reviewed the frozen core and supplemental journeys independently. I did not read previous rounds, other reviewers or aggregate scores. I did not control the desktop or edit application code.

The observed workflows generally tell a new operator what to do next and preserve work after validation errors. Three cells score 8. The member overview needs to explain overdue loan amounts, the loan register needs readable column headings, and a rejected closed-month receipt needs a safe next step for a genuine historical receipt.

## Evidence and limits

- Core evidence is `artifacts/windows-ui-20261204-195701/actions.txt`, its numbered PNG/TXT snapshots, and `artifacts/ux-round-4/ui.log`.
- Supplemental evidence is `artifacts/windows-ui-20261204-195405/actions.txt`, its numbered PNG/TXT snapshots, and `artifacts/ux-round-4/journeys.log`.
- The coordinator confirmed both sets complete before I finalized scores. The core log records 69 successful automated UI checks. I inspected actual screenshots and action sequences, including error states, instead of treating those assertions as proof of usability.
- Both runs launched `artifacts/ux-round-4/app/CooperativeLedger.Desktop.exe`. The coordinator confirmed win-x64 publication and PE machine 0x8664. Desktop DLL SHA256 is `5F5824407FE199564AC2DD7E948A2F2E252E8165AEE3B81040A9262543B2DCAE`.
- The shared brief identifies Windows 11 Home Single Language x64, build 26300. No Windows 10 or 32-bit operating-system result is established here.
- Keyboard evidence uses automated injected keys. Human hesitation, physical keyboard use, screen-reader operation, physical society hardware, power loss and USB removal remain not tested.
- Capture errors appear around core steps 0062 and 0284-0285, and supplemental step 0226. I did not infer the contents of unavailable captures. Startup recovery has visible entry and returned-register evidence, but its missing intermediate confirmation and completion captures are not visually assessed.

A score of 9 means the cited task sequence has no material obstacle for this perspective. It does not establish every possible error or accessibility condition. Financial clarity is N/A for account credentials and backup file operations. The remaining 106 cells have observed evidence. The JSON contains all 108 cells with individual evidence, obstacles and improvements.

## Scores

Criteria follow the shared brief. No overall average is used.

| Workflow | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| B | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| C | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| D | 9 | 9 | 9 | 9 | 8 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| E | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| F | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 |
| G | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 8 | 9 | 9 |
| H | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 | 9 |
| I | 9 | 9 | 9 | 9 | N/A | 9 | 9 | 9 | 9 | 9 | 9 | 9 |

1. Discoverability.
2. Natural task sequence.
3. Navigation and context.
4. Information at the right time.
5. Financial clarity.
6. Forms and data entry.
7. Efficiency for repeated work.
8. Error prevention.
9. Feedback and completion.
10. Recovery and user control.
11. Consistency and language.
12. First use and exceptions.

## Findings below 9

### D5, Financial clarity, score 8

The member overview puts overdue INR 5,000 beside principal and posted interest without explaining that overdue installments are included in the debt. A new operator must open the ledger to resolve whether it is an additional amount.

Add the ledger's explanation beside the member loan totals: overdue installments are part of the debt, not an extra charge. Label the overview value Overdue installments.

Evidence: artifacts/windows-ui-20261204-195701/0183.png and matching action lists principal INR 81,914.86, posted interest INR 899.78 and overdue INR 5,000.00 together. Unlike artifacts/windows-ui-20261204-195701/0157.png and matching action, this overview does not explain that overdue installments are part of the debt.

### F11, Consistency and language, score 8

The loan register splits Member and Repayment inside the words at the captured width. This slows recognition of the two headings.

Give Member ID and Repayment sufficient minimum width, or wrap only at word boundaries.

Evidence: artifacts/windows-ui-20261204-195405/0243.png and matching action visibly wraps Member ID as 'Membe' / 'r ID' and Repayment as 'Repaymen' / 't' in the loan register.

### G10, Recovery and user control, score 8

After a closed-month rejection, the form explains the prohibition but gives no safe next step when the entered date is the actual receipt date. The operator sees a focused editable date with no instruction distinguishing a typo from a genuinely late record.

Add guidance to correct the date only if mistyped. Otherwise cancel, retain the original receipt and ask the administrator to review the closed period. State that changing the actual receipt date is not a correction.

Evidence: artifacts/windows-ui-20261204-195405/0209.png and matching action says backdated corrections are unsupported and retains the receipt. It does not tell staff what to do if the actual receipt date belongs to the closed month.

## Workflow observations

A. The setup form explains the administrator account and password minimum. Accounts names the target operator during reset. Incorrect current passwords preserve the intended new password, and successful own-password changes give a clear sign-in instruction. The pre-sign-in text explains staff recovery and the administrator recovery limit. Core steps 0220-0243 and supplemental screenshots 0001, 0105 and 0117 support these observations.

B. Leading-zero member IDs remain visible, duplicate rejection points at the ID, and member search survives editing and tab navigation. The driver opens details with double-click and injected Enter. A member with no posted history still has an explanation of unposted periods and missing fees. See core 0015 and 0179-0191, and supplemental 0018, 0123-0126 and 0229-0231.

C. Fee setup appears before calculation and supplies the historical date an administrator must cover. The fee form explains inclusive prorating and effective dates. Membership dates explain Calendar and Anniversary billing. The invalid start-date example keeps the form open and names the joining-date limit. See core 0033, 0037 and 0067-0088, and supplemental 0111 and 0155.

D. Year and past dues separates posted amounts from estimates. Filtering to 2025 retains a notice about INR 410 of earlier posted arrears. The member overview distinguishes calculated loans from the register-only loan and preserves the chosen balance date on reopening. The overdue-loan wording still needs the clarification recorded in D5. See core 0059, 0092 and 0183, and supplemental 0056 and 0231.

E. Calculation is explicitly a preview, posting gives a selected payable row, and repeating posting preserves the existing charge. The payment form shows the member, period and remaining amount. Rejected overpayments and impossible dates retain the other fields. A receipt entered after a historical balance date advances the displayed balance to include the new receipt. See core 0037-0048 and supplemental 0041, 0051-0054 and 0142-0150.

F. The loan form keeps member identity and a review summary visible while the fields scroll. Duplicate references and invalid optional dates retain approved terms. Saved terms are described as immutable. Unsupported yearly calculations and administrator-only enablement have explanations. Search and selection survive leaving and returning. The broken header wrapping remains visible in supplemental 0243. See core 0116-0119 and supplemental 0132, 0168-0175 and 0243.

G. The receipt form names the loan and member and explains payment ordering before Save. Saved receipt feedback identifies interest, principal and extra principal. A settled receipt updates the visible balance date and principal without another refresh. Closed-month rejection retains the amount and reference, but needs the genuine-historical-receipt guidance recorded in G10. See core 0144-0175 and supplemental 0083, 0092 and 0209-0213.

H. The interest-close dialog explains the selected month, earlier months, receipt ordering and irreversible closure. The completed March sequence shows the April installment and separate principal and posted-interest totals. Repeating February close leaves the recorded history count unchanged. The zero-rate loan explicitly says it is settled, and the yearly loan explains why calculations are unavailable. See core 0163-0168 and 0119, and supplemental 0096 and 0198-0203.

I. Native file dialogs identify the destination and file type. Filename collisions preserve existing files and explain how to choose another name. The main page shows the last backup time and path. Restore confirmation names the backup, warns about replacement and restored credentials, and reports the retained prior database path after success. Corrupt restore gives a next step. Startup recovery offers to preserve the damaged file. See core 0201-0218, 0260-0267, 0283 and 0289, plus supplemental 0113.

## Wrong financial entry blockers

No wrong persisted financial entry was observed in these supplied sequences. Impossible dates, duplicate member IDs, excessive payments and closed-month receipts were rejected.

G10 is a guidance risk, not evidence that a wrong date was saved. The supplemental driver corrects a rejected date to March. That demonstrates form recovery only. It does not justify changing the real date of a receipt discovered after closure.

This review does not reapprove calculation rules or replace independent expected-result financial tests. It assesses the observed operator workflow.

## Not tested beyond the supplied sequences

The evidence does not establish complete physical-keyboard journeys for every financial form, screen-reader behavior, invalid input for every date control, every possible backup failure, or recovery without a usable backup. Missing startup recovery captures also limit visual assessment of its intermediate dialogs. These observations remain unscored rather than being inferred from successful automated assertions.
