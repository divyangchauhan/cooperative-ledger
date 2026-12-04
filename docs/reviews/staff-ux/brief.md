# Staff workflow review

Requested 4 December 2026. Improve implemented workflows only, keeping approved membership and monthly loan rules unchanged. Do not add allocation previews, automatic billing, statements, imports, fees or yearly calculations. Preserve the theme. No commits, pushes or publication are authorized.

Baseline is main e10e39a, verified clean and identical to origin/main after fetch. Work branch is feature/staff-workflow-ux. Linear tools are unavailable, so this is the local tracking record.

## Independent assessment

Three reviewers use separate perspectives: new staff operator, experienced society bookkeeper, and interaction/accessibility reviewer. Each scores all 12 criteria for all nine workflows. Read only the shared evidence and your own report. Do not inspect another reviewer's report or a score aggregate before submitting. Do not control the desktop concurrently. Do not change application code.

Scores must cite an action sequence or observation from the evidence. Below 9, identify the exact obstacle and a concrete improvement. Unsupported behavior is not tested and unscored. N/A needs justification. Compilation and automated assertions do not prove natural workflow or screen-reader usability. The driver follows a predetermined sequence, so its timings do not measure human hesitation. Judge avoidable steps and ambiguity from the actual screens and transitions.

Use a JSON array of 108 cells, each with workflow, criterion, score, evidence, obstacle, improvement. A score may be null only with an explicit not-tested or N/A reason. Also write a readable report and list any wrong-financial-entry blocker separately.

## Criteria

1. Discoverability. Obvious entry points for members, dues, loans and backups.
2. Natural task sequence. Follows operator intent without unrelated detours.
3. Navigation and context. Clear member, loan and period; useful search, selection and date survive returning.
4. Information at the right time. Enough to decide or act without overload.
5. Financial clarity. Distinct assessed, paid, outstanding, overdue, principal and interest; explicit posted values, estimates and balance dates.
6. Forms and data entry. Understandable labels, defaults, field order, dates and INR; validation preserves work.
7. Efficiency for repeated work. Avoid repeated selection and entry; practical keyboard operation.
8. Error prevention. Prevent wrong member/period, duplicate, invalid amount and closed period with guidance.
9. Feedback and completion. Clear processing, success/failure, updated records and next action.
10. Recovery and user control. Predictable cancel/back/unsaved edits and explanation of irreversible consequences.
11. Consistency and language. Consistent actions, terms, buttons, dates and amounts appropriate to society work.
12. First use and exceptions. Explain empty records, missing fees, role restrictions and backup failures with a next step.

1 to 3 means blocked or seriously confusing. 4 to 6 requires explanation or substantial avoidable work. 7 to 8 means understandable with identifiable friction. 9 means clear and efficient with no material obstacle. 10 means exceptionally resolved across normal and difficult cases.

## Workflows and shared scenarios

| Workflow | Scenarios |
| --- | --- |
| A | First-run society/admin setup; create staff; incorrect sign-in; administrator resets staff password; own-password change; restored credentials. Inspect recovery guidance before sign-in. |
| B | Create leading-zero ID; duplicate rejection; search and edit; double-click and Enter to open details; no-history member; return after navigating elsewhere; preserve search and selected row. |
| C | Missing fees before calculation; admin adds dated policies; staff restrictions; inclusive membership dates; monthly/calendar and yearly/anniversary; historical charges unchanged. |
| D | Multiple years, unpaid and partially paid periods, earlier arrears with year filter; unposted estimates and missing policies; balance date; member overview across multiple loans. |
| E | Preview and explicitly post a charge; repeat without duplicate; partial and full dues receipts; overpayment then correct in the same form; historical balance date followed by payment and visible new balance. |
| F | Record monthly and register-only yearly disbursements; immutable approved terms, duplicate reference recovery; multiple loans for a member; policy eligibility and staff restriction. |
| G | Approved late 5,000 receipt, partial 500 receipt, 14,500 arrears plus extra principal; closed-month rejection; correction without losing fields; settled zero-rate loan; receipt entered after viewing earlier balance date. |
| H | Explicit March interest close; posted balances and installments; earlier months posted by receipt as documented; closed month and receipt ordering guidance; settled and register-only cases. |
| I | Native backup/export dialogs, files and last-backup feedback; existing filename rejection and cancellation; corrupt restore, cancelled restore, valid restore and prior copy; startup damaged-database recovery. |

All names, accounts and financial records are synthetic. The core driver uses Asha S. Shah, ID 0012, approved monthly example amounts and yearly register-only terms. Supplemental journeys cover no-history, missing historical policy, settled loans, invalid dates and resuming work. Action logs count field entry, selection, navigation and command activation as meaningful steps. Snapshots precede commands and follow assertions; file numbers map to actions.txt. Sensitive fields are redacted. Synthetic databases, credentials, binaries and raw captures remain under ignored artifacts.

## Acceptance and limits

Compare the median of three scores for every applicable cell, never an overall average. Every applicable median must reach 9, and any unresolved wrong-entry blocker fails acceptance. Untested scenarios do not pass. Stop after at most six implementation/review rounds or when evidence shows progress has stalled. Report human owner feedback separately from council judgments and automated observations.

The available test system is Windows 11 Home Single Language x64, build 26300. Record the architecture of each executable actually run. Windows 10, a 32-bit Windows installation, screen readers, physical society hardware and power-loss/USB removal are not established by these runs.
