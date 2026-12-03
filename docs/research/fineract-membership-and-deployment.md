# Fineract membership and dedicated VM deployment

Research and synthetic test date: 3 December 2026.

Payment allocation previews and an in-app Excel upload are outside the first release. The README now reflects this clarification. Loan configuration and statement findings are in [the companion research](fineract-loans-and-statements.md). The accepted [stack ADR](../adr/0001-first-release-stack-and-hosting.md) still chooses the custom NestJS ledger; adopting Fineract would require revising that decision. This note proposes a deployment, not a completed production setup.

## Membership charges

Fineract does support recurring monthly and annual fees on savings accounts. Mifos documents monthly, annual and weekly savings fees; client charges are a different charge category. The UI can label a zero-interest savings product “Membership”, but that does not change how balances and unpaid periods work. [Official charge documentation](https://docs.mifos.org/mifosx/user-manual/for-administrators-mifos-x-platform/administration/products/charges)

A fresh synthetic test on the existing ARM64 development-image pilot established:

- A zero-interest INR savings account accepted a monthly flat INR 100 fee, recurring every month, first due 1 October 2026.
- At zero balance, paying the fee was rejected with `error.msg.savingsaccount.transaction.insufficient.account.balance`.
- Before funding, the charge exposed its oldest due date and INR 100 outstanding. It did not expose three separate INR 100 unpaid invoices for October, November and December.
- After recording an external receipt as a INR 300 deposit, a manual fee payment deducted INR 100 and advanced the recurring charge to 1 November.
- Running the built-in `Pay Due Savings Charges` job collected the remaining INR 200 and advanced the next due date to 1 January 2027. The account balance was zero and total fee charges were INR 300.
- This tested the monthly route with overdraft disabled. Annual fees are documented but were not separately exercised. The pilot has no accounting mappings on this savings product; production GL mappings need validation.

Test script: `/home/ubuntu/mifos-evaluation/backend-tests/membership-savings.py`. Captured evidence is in the same directory under `membership-savings-*.json`. These files belong to the local synthetic pilot and are not production fixtures. The first exploratory attempts had request-validation errors; the final zero-balance evidence records the actual insufficient-funds rejection.

The inspected [charge model](https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-savings/src/main/java/org/apache/fineract/portfolio/savings/domain/SavingsAccountCharge.java) resets the outstanding amount for the next recurring cycle. The [savings write service](https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/fineract-provider/src/main/java/org/apache/fineract/portfolio/savings/service/SavingsAccountWritePlatformServiceJpaRepositoryImpl.java) checks available balance and advances due dates as fees are paid. The inspected source and the running development image are separate evidence; do not assume identical commits.

### Recommended mapping

If membership is prepaid, use one zero-interest savings account per member, monthly or annual fee configuration, receipts as deposits and automatic fee collection. The frontend can present it as a membership balance. Validate partial receipts, fee-policy changes, missed cycles and historical import before accepting this mapping.

If membership is billed in arrears and the society needs a separate unpaid amount for each month/year, prefer dated client charges. A small scheduled billing job creates one charge per member and billing period through Fineract's APIs. Store the policy version, applicable amount, period and returned charge ID in an integration table. Enforce a unique member/period key and reconcile uncertain API results before retrying; a local unique key alone does not solve a network failure after the remote write. Payments, balances and charge history remain in Fineract. This preserves the society's dues model without changing Fineract's financial engine.

Do not enable overdrafts just to disguise dues as negative savings balances. That changes financial semantics and needs an explicit decision. A frontend rename alone also does not supply historical per-period arrears, effective-dated fee policies or separate invoices.

## Scripted migration

Use an Excel parsing script and Fineract's public APIs to create members, approved/disbursed loans, dated charges and historical payments in the required sequence. Keep dry-run output, source IDs, exact-match skips, conflict records and balance reconciliation. This is import tooling, not a new in-app feature.

Avoid raw SQL inserts into Fineract's business tables. The command flow enforces validation and updates schedules, balances, journals and command history; direct writes bypass those processes. This recommendation follows the documented [command processing architecture](https://fineract.apache.org/docs/stable/#_command_processing) and the successful backdated API tests in the local pilot. Duplicate external-ID rejection helps but does not itself implement idempotent migration. Keep imported transactions on their actual dates and verify both opening and closing balances against the workbook.

## Proposed dedicated Oracle VM

Use one Ubuntu 24.04 ARM64 VM with 2 OCPUs and 12 GB RAM, running Docker Engine and Compose. This matches the tested host architecture and the currently documented Always Free A1 allowance. Capacity still depends on the tenancy's home region. [Oracle allowance](https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm)

Oracle explicitly permits one Free Trial/Always Free account per person and prohibits attempts to create multiple free accounts. Do not assume another personal account is eligible. Use an eligible cooperative-owned arrangement confirmed with Oracle, or an existing eligible tenancy; the ownership label alone does not establish eligibility. [Oracle signup conditions](https://signup.oraclecloud.com/?language=en)

Run these services in one Compose project:

1. Nginx and automatic certificate renewal terminate public HTTPS and serve the staff frontend under the society's domain.
2. One Fineract application instance handles API traffic and its scheduled jobs. Use single-instance defaults; add no worker cluster or broker unless a selected feature actually requires it.
3. PostgreSQL runs on a private Docker network with no public database port. Match its major version to the selected Fineract release.
4. The Mifos web app provides the initial staff interface. A cooperative-specific frontend and small billing/report adapter can reuse the same backend later.
5. A scheduled import/billing process and backup job run with limited credentials. Keep administrative credentials out of frontend code.

Expose only HTTPS, certificate-renewal HTTP if required, and SSH restricted to approved access. Proxy the frontend and API under one HTTPS origin. Keep Fineract's application port and PostgreSQL inaccessible directly from the internet. Apache recommends a TLS-terminating reverse proxy. Docker documents single-server Compose deployment. [Fineract HTTPS guidance](https://fineract.apache.org/docs/stable/#_https), [Compose production guidance](https://docs.docker.com/compose/how-tos/production/)

Suggested initial sizing, to be measured: a 2 GB Java heap with additional container headroom, modest PostgreSQL connections and memory, and room for the OS, reports and jobs. The pilot started comfortably on this host, but it did not test production resource limits or large imported history. A 50 GB boot volume plus 100 GB persistent data volume is a reasonable starting allocation within the currently documented 200 GB combined boot/block allowance. This is a recommendation, not a requirement to allocate the full free quota.

Select a released Fineract version and compatible Mifos web build, verify their ARM64 artifacts, and pin exact image digests. Apache's site currently lists 1.16.1 as stable. Do not assume the same Docker tag exists or contains an ARM64 image; if necessary build a controlled image from the verified release artifact with its supported ARM64 Java runtime. Repeat the acceptance tests on that exact combination. [Apache releases](https://fineract.apache.org/#downloads)

The current pilot configuration is not a production template. It includes demo credentials, `test,diagnostics` profiles and an insecure HTTP-client setting. Remove development profiles, use private credentials and named staff accounts, configure authentication and trusted proxy handling, enable appropriate health checks/restart policies/log rotation, and retain data outside container writable layers. Upstream explicitly warns that its trial Docker configuration is not production ready. [Pinned upstream README](https://github.com/apache/fineract/blob/50afde046f3c003b07b69a3564237a96b2a37b74/README.md#how-to-run-for-production)

Carry forward the ADR's hourly encrypted off-VM backup plan. Back up the tenant registry database, each tenant database, uploaded documents and deployment configuration. Store credentials/decryption keys separately. Test restoration before real data and before upgrades. PostgreSQL volume snapshots are not a substitute for a tested database backup. Oracle may reclaim idle Always Free instances; a second volume inside the same tenancy is not independent recovery. Verify off-VM storage costs against the society's cap. [Existing recovery decision](../adr/0001-first-release-stack-and-hosting.md#recovery), [Oracle idle-instance policy](https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm)

No VM has been provisioned or deployed by this research. Once an eligible VM exists, deployment needs its SSH access, the society domain/DNS route and the chosen release pair. A production configuration should be prepared and validated separately from the pilot before real records are imported.
