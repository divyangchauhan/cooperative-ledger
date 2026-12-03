# Cooperative Ledger

Read README.md, CONTEXT.md and docs/adr/ before changing application behavior. The accepted desktop decision supersedes ADR 0001.

Keep financial and application logic outside WPF. Local mode calls application operations directly. A future server must own the same operations and the only writable database.

Preserve the palette and typography in the desktop resource dictionary. Use synthetic records for development. Financial work needs approved worked examples and independent expected-result tests; unresolved rules are listed in docs/specs/desktop-foundation.md.

Use Linear for specs and tickets and GitHub for branches and PRs. If Linear is unavailable, retain a local spec and report the tracking gap. Commit, push and publish only when requested. Preserve unrelated work. Use DiffVouch and subagents only when explicitly requested.

Run the solution tests and Windows build after behavioral changes. Verify actual Windows interaction separately from compilation. Record which Windows versions were actually tested.

Write plain, specific prose. Avoid em dashes, promotional language and generic conclusions.
