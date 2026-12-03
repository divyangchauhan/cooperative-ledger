# Fineract loan rules and printable statements

Research date: 3 December 2026. This is a source review, not a new deployment test.

## Decision supported by the evidence

Fineract is a plausible configurable loan backend. It is not yet a demonstrated match for the cooperative's exact daily closing balance, monthly posting, and unchanged-installment prepayment rules. Those rules need an accepted example on the chosen release. For dues billed in arrears, plan for custom membership billing and statement composition even if Fineract owns the loan ledger. A later live test confirmed recurring savings fees for a prepaid membership model; see [membership and deployment findings](fineract-membership-and-deployment.md).

Payment previews are no longer required for this evaluation. Excel migration will be a custom script. Neither is treated as a missing packaged feature that blocks adoption.

The accepted [stack ADR](../adr/0001-first-release-stack-and-hosting.md) currently assigns the ledger to NestJS/PostgreSQL. Adopting Fineract would change that decision; this research does not change it. The [README](../../README.md) defines the statement fields and historical balances required.

## Evidence and version boundaries

Inspected official source checkouts:

- Apache Fineract commit [`50afde046f3c003b07b69a3564237a96b2a37b74`](https://github.com/apache/fineract/tree/50afde046f3c003b07b69a3564237a96b2a37b74), available locally at `/tmp/fineract-pilot-src`.
- Mifos web app commit [`0892bc7396a9b4e815a2b32c123a3c32af2907e1`](https://github.com/openMF/web-app/tree/0892bc7396a9b4e815a2b32c123a3c32af2907e1), available locally at `/tmp/mifos-web-src`.

The existing [synthetic backend assessment](/home/ubuntu/mifos-evaluation/backend-tests/ASSESSMENT.txt) describes a development-image pilot. Its observations below are captured evidence, not independently rerun tests or certification of a stable release. Do not assume the source checkout SHA equals the running image SHA without checking the image provenance.

Official versioned documentation for [1.13.0](https://fineract.apache.org/docs/1.13.0/) describes advanced allocation. The [legacy API reference](https://fineract.apache.org/docs/legacy/index.html) remains useful for API concepts but is not a complete contract for every current release. All source-specific statements below refer to the pinned commits.

## Loan rules

Daily calculation, balance recalculation, repayment frequency, accounting accrual and compounding are separate concerns. Setting daily interest alone does not establish daily interest on actual closing principal. Fineract's [interest recalculation design](https://cwiki.apache.org/confluence/spaces/FINERACT/pages/66852838/Interest+Amount+Recalculation+for+Loan+Accounts) describes rest frequency and schedule changes following early or late payment. The product API exposes `interestCalculationPeriodType`, `isInterestRecalculationEnabled`, `recalculationRestFrequencyType`, day-count choices and a compounding method. See the [product validator][validator].

The pilot provides useful but limited evidence:

- INR 36,500 at 10% actual/365 accrued INR 290 for 29 elapsed days. Repeating accrual to the same date added no records.
- A 12-month repayment interval produced yearly installments while periodic accrual recognized interest independently. Monthly repayments use the repayment interval settings; annual installments need not imply annual accounting accrual.
- A principal-first INR 10,000 payment mid-period reduced principal immediately. The two 15-day spans produced INR 258.90, matching the tested principal-balance formula.
- With the tested interest-first strategy, the result differed from a simple posted-principal oracle. The allocation and recalculation configuration therefore matters to whether the society's rule is met.

For periodic accrual, the actual command is `POST /fineract-provider/api/v1/runaccruals`, with `tillDate`, `dateFormat` and `locale`. The [API resource][accrual] and its [write service][accrual-service] call periodic loan accrual processing. The pilot used accounting rule 3. A deliberately configured monthly execution policy can separate recognition from yearly repayments, but the pilot's 30 November cutoff recognized 29 days from 1 November, while 1 December recognized 30. This does not prove the requested month-end closing-day convention. Accounting recognition also does not by itself make interest a separately payable monthly installment. Agree what “post monthly” means before accepting the configuration.

### Extra principal and allocation

The cumulative schedule's [reschedule strategy enum][strategies] includes `REDUCE_NUMBER_OF_INSTALLMENTS`, value 2, as well as reducing EMI and rescheduling repayments. This establishes built-in term-reduction capability. It does not establish that every future unpaid installment stays unchanged under every payment strategy.

In the pilot, maturity moved earlier and later installments retained INR 1,065.26. However, allocation into the next period left only INR 94.83 unpaid there. The exact requirement to keep the next and subsequent installment amounts steady remains unproven.

Fineract offers predefined transaction processing strategies and advanced per-transaction allocation. The [official allocation source documentation][allocation] describes configurable ordering of past-due, due and future principal, interest, fees and penalties, with future payment allocation to the next installment, last installment or across future installments. The default rule is required; product allocation changes apply to newly created loans. Apache's [FINERACT-1968](https://issues.apache.org/jira/browse/FINERACT-1968) lists fix versions 1.10.0 and 1.10.1.

A material compatibility limit appears in the inspected [validator][validator]: progressive schedules reject reschedule strategies other than `ADJUST_LAST_UNPAID_PERIOD`, while cumulative schedules reject that strategy. Do not propose “advanced allocation plus reduce-number-of-installments” as an already verified combination. Progressive behavior needs its own acceptance test. Allocation to future dues and a contractual term reduction are different operations.

## Reports, engines and statements

Fineract has report definitions and execution infrastructure. Its initial data contains reports such as `Client Listing` and `Expected Payments By Date - Basic`; these are operational tables, not the specified member statement. See the [initial report data][initial-data]. Historical sample SQL also contains Pentaho report names, including `Loan Account Schedule`. Those rows do not establish that a fresh deployment has a working renderer or matching report template.

Apache [FINERACT-2481](https://issues.apache.org/jira/browse/FINERACT-2481), fixed for 1.15.0, removed Pentaho reports from initial report-table data. Treat older instructions for Pentaho layouts as version-dependent. In the inspected core source, the concrete report processor handles `Table`, `Chart` and `SMS`; the report service interface permits other implementations. If a definition names an engine without an installed implementation, `runreports` throws `err.msg.report.service.implementation.missing`. See the [dispatcher][runreports] and [table processor][table-processor].

The current core does include a [PDF table exporter][pdf-export]. It uses `exportPDF=true`, whereas older or extension renderers may use `output-type=PDF`. A generic table PDF is not evidence of a branded A4 member statement with historical opening balance and period-end arrears. Mifos also has a [client-side repayment schedule PDF export][schedule-ui] and UI support for Pentaho/BIRT in its [report service][mifos-reports]. Frontend support does not install either backend engine or its templates. A repayment schedule PDF is not a loan transaction statement.

### Exact useful endpoints

Paths below include the usual `/fineract-provider/api` deployment prefix. Tenant and authentication headers are also required. Verify them against the selected release.

| Endpoint | What it supplies |
| --- | --- |
| `GET /v1/reports` | Registered report definitions. |
| `GET /v1/runreports/{reportName}` | Executes an installed report by its exact URL-encoded name. Parameters are report-specific, commonly `R_...`; adding date parameters does not make every report date-aware. |
| `GET /v1/runreports/availableExports/{reportName}` | Available export types in the inspected build. |
| `GET /v1/runreports/{reportName}?exportPDF=true` | Core table PDF export where supported. `exportCSV=true` selects CSV. |
| `GET /v1/loans/{loanId}?associations=repaymentSchedule,transactions,charges` | Loan data, schedule, transactions and charges for composing a statement. This is JSON, not a rendered statement. |
| `GET /v1/loans/at-date/{loanId}?date=2026-11-30&dateFormat=yyyy-MM-dd&locale=en` | Loan balance and arrears data at a date in the inspected source. |
| `GET /v1/loans/at-date/external-id/{loanExternalId}?date=2026-11-30&dateFormat=yyyy-MM-dd&locale=en` | Equivalent lookup using external ID. |
| `GET /v1/clients/{clientId}/charges` and `GET /v1/clients/{clientId}/transactions` | Client charge and payment records to support a custom dues statement. |

Sources: [report dispatcher][runreports], [loan resource][loans], [point-in-time resource][at-date], and the [legacy client API](https://fineract.apache.org/docs/legacy/index.html). No dedicated `/loans/{id}/statement?fromDate=...&toDate=...` route was found in the inspected core loan resources. Do not invent that endpoint or a guaranteed installed report named `Loan Account Statement`.

The [point-in-time implementation][at-date-service] removes later transactions and charges from an in-memory loan and reprocesses the schedule as needed. Its [response][at-date-data] contains principal, interest, fees, penalties, totals and arrears. It is a useful candidate for historical balances, not a complete date-range statement or an immutable historical snapshot. Its behavior after reversals, corrections and term changes needs testing; it was not exercised in the supplied pilot.

## Remaining work and acceptance gates

Membership charges are usable ledger records, but the pilot rejected monthly client-charge recurrence. A small service must generate dated dues under effective-dated policies and prevent duplicate member/period charges. Statements then need composition, opening balances from prior records, transactions in the selected period, period-end arrears, and a print layout. Derive them from posted records and tested historical calculations; today's summary is insufficient for a past-period closing balance.

Before adoption, test one society-approved loan through a partial payment, a late payment, extra principal and a month boundary. Require exact principal, interest, allocation, next unpaid installment, maturity and monthly posting matches. Test both statements across a period containing imported history and a correction. Verify opening plus period movements equals closing under the agreed sign conventions. Confirm A4 page breaks and repeated headings. Run these gates on a pinned deployable release and record the configuration and image digest. No running-system changes were made for this research.

[validator]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-loan/src/main/java/org/apache/fineract/portfolio/loanproduct/serialization/LoanProductDataValidator.java
[strategies]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-loan/src/main/java/org/apache/fineract/portfolio/loanproduct/domain/LoanRescheduleStrategyMethod.java
[allocation]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-doc/src/docs/en/chapters/architecture/advanced-payment-allocation.adoc
[accrual]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-accounting/src/main/java/org/apache/fineract/accounting/accrual/api/AccrualAccountingApiResource.java
[accrual-service]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/accounting/accrual/service/AccrualAccountingWritePlatformServiceImpl.java
[initial-data]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/resources/db/changelog/tenant/parts/0002_initial_data.xml
[runreports]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/infrastructure/dataqueries/api/RunreportsApiResource.java
[table-processor]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/infrastructure/dataqueries/service/DatatableReportingProcessService.java
[pdf-export]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/infrastructure/dataqueries/service/export/PdfDatatableReportExportService.java
[schedule-ui]: https://github.com/openMF/web-app/blob/0892bc7396a9b4e815a2b32c123a3c32af2907e1/src/app/loans/loans-view/repayment-schedule-tab/repayment-schedule-tab.component.ts
[mifos-reports]: https://github.com/openMF/web-app/blob/0892bc7396a9b4e815a2b32c123a3c32af2907e1/src/app/reports/reports.service.ts
[loans]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/portfolio/loanaccount/api/LoansApiResource.java
[at-date]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/portfolio/loanaccount/api/pointintime/LoansPointInTimeApiResource.java
[at-date-service]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/portfolio/loanaccount/service/LoanPointInTimeServiceImpl.java
[at-date-data]: https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/portfolio/loanaccount/data/LoanPointInTimeData.java
