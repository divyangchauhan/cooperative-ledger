# Ledger location selection

The owner requested this workflow and a PR on 8 December 2026. Linear is unavailable in this session, so this local spec is the tracking record.

- First launch offers Create a ledger and Open an existing ledger. A visible previous AppData ledger also enables Copy previous ledger.
- Staff can browse or enter a full folder path. Creation requires an empty destination. Opening requires ledger.sqlite. Cancel changes no ledger or saved location.
- Remember the folder only after the database opens. Missing, inaccessible or invalid saved locations return to the chooser. Never silently replace missing records with a new database.
- Active ledgers require a local fixed drive outside AppData, system directories, the installation folder and known OneDrive roots. Reject junctions and symbolic links. Other sync tools are not reliably discoverable; the chooser explains that their folders must not hold an active database.
- Copy previous ledger acquires both folder locks and takes a validated SQLite backup, including committed WAL pages. Publish the copy only after validation. Preserve the original database and its prior backups. Staff then use the new copy; the copies do not synchronize.
- Preserve existing local account checks, backup recovery and financial rules. Tests use synthetic ledgers and isolated preferences. The --data-dir development override remains explicit and does not change saved preferences; --profile-dir exercises normal selection with isolated preferences and a synthetic previous-ledger folder.
- Remove unvirtualizedResources and its virtualization properties from MSIX. Keep runFullTrust. Bump the application to 1.0.1 and package to 1.0.1.0.
- Verify create, reopen, missing-folder recovery, cancel, migration, concurrent access rejection and packaged uninstall/reinstall retention. Record actual Windows versions tested.
