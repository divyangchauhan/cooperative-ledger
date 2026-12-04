# Membership dues workspace

The owner selected prototype layout A and authorized implementation on a new branch from main on 4 December 2026. Base: 9c7d3d3, the merge of PR 3. Branch: feature/membership-dues-workspace.

Linear tools were unavailable. This local spec records the work; no Linear ticket exists for it.

Keep member search and selection on the left. On the right, show member identity and terms, all-year posted totals, period history and the selected period's action. Use the existing WPF palette and typography. Search is by name or Member ID and preserves leading zeros.

Use GetDuesHistory for posted and proposed periods. Retain year and pending filters, earlier-year unpaid context and the balance date. Mark estimates, missing policies and overlapping proposals. Reading and filtering must not write charges. All-year totals exclude unposted estimates.

For unposted periods, require Calculate charge before Post charge. Changing the member, date or refreshed data invalidates that review. Missing fees and overlapping proposals block posting. Existing charges retain their recorded terms and amounts.

For posted periods, use an inline receipt form. Show the remaining amount after all recorded payments separately from balances at the chosen date. Reject overpayments through the existing application operation and retain the fields after validation errors. Fully paid periods have no payment form. Saving a receipt refreshes balances and advances the balance date when necessary.

Keep membership date and administrator fee-policy dialogs. Keep the existing history window available for navigation from member details. At minimum window height, the right pane scrolls independently of the member list.

Financial rules, database schema, loans and member registration are unchanged. Verification covers missing fees, reviewed quote invalidation, partial payments, overpayments, selection from member details, empty searches, overlapping proposals and native Windows date entry.

## Visual fidelity correction

After comparing the first implementation with prototype A, retain its card framing, pale green selections, status badges, row actions and two-column payment fields with a full-width reference. Keep the main palette unchanged; the pale green and warning shades match the prototype. Scope local control styles to membership dues. The shared workspace tab headers use the prototype's flat underline. Billing information expands the less frequent period and policy controls. Keep native date entry and real year/balance-date filters.
