---
status: superseded by ADR 0002
---

# First-release stack and hosting

Superseded by [ADR 0002](0002-local-windows-desktop.md). The original decision below is retained as history from the earlier repository.

## Decision

Host the first release on one Oracle Cloud Always Free Ampere A1 ARM VM in a cooperative-owned tenancy. Run the web frontend, backend and self-managed PostgreSQL on that VM. Serve staff through HTTPS on the existing subdomain. Keep PostgreSQL private and store its data on persistent block storage. Use named staff accounts and enforce staff and administrator permissions on the server. Reserve policy changes and imports for administrators.

Build the staff interface as an Angular single-page application and the API with NestJS in one Nx monorepo. Serve the Angular build on the existing subdomain and route API requests to NestJS on the same VM. Implement membership billing, loan calculations and payment posting in the cooperative's own NestJS backend. It enforces staff permissions and stores the ledger in PostgreSQL. Use Auth0 for managed staff sign-in. NestJS maps the verified identity to an active staff record and role in PostgreSQL. Confirm the cost of the staff-only Auth0 tenant before launch. [Framework and sign-in comparison](../research/div-7-application-and-staff-sign-in.md) [DIV-7](https://linear.app/divyangchauhan/issue/DIV-7/choose-the-first-release-stack-and-hosting-model)

## Rationale and consequences

A single VM can run standard PostgreSQL with transactions and ordinary SQL reporting. PostgreSQL logical backups can be restored on another host, including the existing office computer. The recurring cost target is ₹0 and the total cap is ₹100/month including backups. The cooperative owns VM and database patching, monitoring, and recovery. App and database availability depend on the same VM. Verify Always Free capacity in the cooperative's home region. Oracle may reclaim lightly used instances, so plan for recovery even when replacement capacity is unavailable. [Research and alternatives](https://github.com/divyangchauhan/cooperative-ledger/blob/cc6fbc4/docs/research/div-7-stack-and-hosting.md#comparison-against-the-14-criteria) · [DIV-6](https://linear.app/divyangchauhan/issue/DIV-6/decide-first-release-hosting-requirements)

## Recovery

Take a compressed PostgreSQL dump every hour, encrypt it on the VM and upload it to a private Backblaze B2 bucket owned by the cooperative. Keep 24 hourly, 7 daily and 4 weekly restore points. Verify each upload. The office computer pulls a verified encrypted copy weekly. Keep the recovery credentials and decryption key outside OCI. Name a backup owner, alert them on failures or missed runs, and review backup status weekly. Measure peak storage after a representative import to verify the ₹0 backup budget. [Cadence, storage and restore research](../research/div-7-database-backups.md)

Before using real records, verify the complete recurring cost and rehearse restoring the app, staff access and PostgreSQL data on the existing office computer without OCI access. Verify member counts, reconcile balances, and test posting a payment and printing a statement. Restore service within one day and keep one writable ledger during recovery. [PostgreSQL logical backups](https://www.postgresql.org/docs/current/backup-dump.html)

## What the release carries forward

- **Member register.** Staff can list, add and edit members, and search by Member ID or full name. The list shows Member ID, full name, and date joined, ordered by full name and then Member ID. Preserve the prototype's required fields and unique text Member ID, including leading zeros. If the prototype contains real records, reconcile them with the workbook before cutover. Confirm whether Member ID is stable enough to match historical rows. [DIV-9](https://linear.app/divyangchauhan/issue/DIV-9/confirm-the-excel-workbook-and-reconciliation-inputs) · [Prototype model and register](https://github.com/divyangchauhan/cooperative-ledger/tree/165c55fdbd7830c73fb0b4f7a22bd375c9bb0f0a/members)
- **Excel migration.** Parse the workbook's full available history in a controlled import tool on a staff-approved machine. Preview proposed changes, skip exact matches, and flag conflicts. Apply approved, bounded batches using stable source IDs where available. Verify that re-running the file adds no duplicates and reconcile balances before cutover. Test a representative import on the VM. [SheetJS read options](https://docs.sheetjs.com/docs/api/parse-options/)
- **Statements.** Render membership fee and loan previews from the same posted records as the ledger balances, including imported history. Use print CSS for A4 and the browser's print or save-to-PDF dialog. Verify readable page breaks and repeated transaction headings on the browsers staff use. See the [first-release scope](../../README.md#statements). [CSS Paged Media Level 3](https://www.w3.org/TR/css-page-3/)
