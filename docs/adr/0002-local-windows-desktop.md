---
status: accepted
supersedes: 0001-first-release-stack-and-hosting.md
---

# Local Windows desktop

Build Cooperative Ledger in C# with WPF on .NET 10 LTS and local SQLite. This decision supersedes ADR 0001 in full. Its decision text is retained as the historical cloud decision from the earlier repository. The society has fewer than 100 members and one operator initially. Offline operation and simple recovery matter more than web deployment or retaining the early Angular login screen.

Keep domain types and application operations independent of WPF. The desktop calls them directly. A future ASP.NET Core host may expose those operations with server-side permission checks. Clients will depend on the main computer being available and will never open its SQLite file. There is no network listener, service, cloud, Docker, Fineract, Auth0 or database synchronization in the first increment.

Use local administrator and staff accounts with salted password hashes. The administrator resets staff passwords. The owner accepts ordinary local file access; database and backup encryption are not required. Recovery uses consistent SQLite backups, validated restores and a retained pre-restore copy. Users can save backups outside the computer. Excel exports provide readable business records but do not replace complete backups.

Store data under the current Windows user's local application data directory, outside the installation. Application staff accounts share that Windows profile in this increment. Separate Windows profiles and remote clients require a later machine-wide storage decision.

Target Windows 10 and 11 on x86 and x64 computers. Record tested editions and builds; Microsoft runtime support and observed compatibility are different claims. Windows 7 remains a desired compatibility target but requires a separate framework decision because .NET 10 cannot run there. Ship the runtime with offline Windows distributions. Preserve existing design colors and Arial/Georgia typography as WPF resources.
