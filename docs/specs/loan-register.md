# Loan register

The owner requested loan work after the membership PR on 4 December 2026, then asked us to research Indian bank and cooperative-bank practice for the financial rules. The [research](../research/indian-bank-loan-rules.md) and [proposed monthly worked example](loan-calculation-proposal.md) are ready for review. This increment records loans already approved and disbursed by the society. It does not approve or transfer money.

## Included

- Select an existing member and record a text loan reference, original principal, fixed approved annual rate, approval date and disbursement date.
- Store monthly or yearly repayment frequency separately from interest-posting frequency. Default interest posting to monthly. Do not offer fortnightly repayment.
- Optionally record the first installment date and agreed installment amount together, as supplied by the society. Do not calculate an EMI or assume a term length.
- Keep recorded terms immutable, including the annual rate. Record the operator and timestamp, reject duplicate references and make retries idempotent.
- Search by loan reference, member ID or member name. Show original principal as original principal, never as an inferred current outstanding balance.
- Include loan records and their change history in SQLite backup/restore and full Excel export. Upgrade older databases only after retaining a safety copy.

## Approved monthly calculations

Daily closing principal interest, a fixed approved annual rate and monthly default interest posting are the accepted direction. The owner requested research into Indian bank practice. Research must distinguish bank-specific contracts from uniform rules and must not assume that a housing cooperative is an RBI-regulated bank.

The owner approved [monthly-principal-v1](loan-calculation-proposal.md) on 4 December 2026. An administrator assigns that immutable policy to an eligible loan through an audited operation. The loan must have monthly repayment and monthly interest posting, an agreed installment above its maximum initial monthly interest, and a first due date on the first of the month after disbursement. Other terms remain register-only.

Month-end posting stores interest and the next month's due installment. Receipts automatically post earlier completed months and create due installments before allocating the payment. Interest, installments, payments and their allocations are append-only records. Repeated month-end posting or the same payment request does not duplicate records. A failed payment writes nothing, including its proposed catch-up postings.

Receipts must be entered in date order, before their month is closed. Corrections, reversals and historical migration need separate operations and are not enabled. Reads show only posted records, with principal, posted unpaid interest and overdue installments separately. The UI reports the latest closed month so unposted periods are visible.

Yearly calculations, custom first-due dates, fees and fee allocation remain pending. No fortnightly repayment is offered. Existing approved terms cannot be silently replaced with this policy.

Linear is unavailable. This spec remains local. The membership PR is separate from this increment.
