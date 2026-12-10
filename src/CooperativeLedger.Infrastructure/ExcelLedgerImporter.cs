using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Infrastructure;

public sealed partial class ExcelLedgerExporter
{
    public void SaveTemplate(string destination)
    {
        // Generate the actual export layout, so template and export headers cannot diverge.
        var temporary = Path.Combine(Path.GetTempPath(), $"ledger-template-{Guid.NewGuid():N}.xlsx");
        try
        {
            Export(new("", DateTimeOffset.UtcNow, [], [], []), temporary);
            using var workbook = new XLWorkbook(temporary);
            var instructions = workbook.Worksheets.Add("Import instructions", 1);
            var lines = new[]
            {
                "Cooperative Ledger Excel import template",
                "Start with Members. Copy values, not formulas, into Member ID, Full name and Joining date. Keep headers unchanged.",
                "Format Member ID as Text BEFORE pasting, so 0012 stays 0012. Numeric Member IDs are rejected because lost zeros cannot be recovered.",
                "Use dates yyyy-MM-dd, or Excel date cells without a time. Use plain INR amounts, at most two decimal places. No currency symbols or thousands separators.",
                "For NEW members only, leave Internal ID and Revision blank. Leave membership fields blank for yearly/calendar membership starting on the joining date.",
                "Example, not an imported row: Member ID 0012; Full name Meera Shah; Joining date 2024-01-01.",
                "To import an app export, keep all exported IDs, linked rows, calculation details, allocations and Entry order values. Do not replace IDs with names.",
                "The other sheets are for complete exported records, not opening balances. Do not invent historical deposits, payments or interest to make a balance match.",
                "Posted balance INR and Extra principal INR are reconciliation checks. Editing a balance does not create money or a transaction.",
                "Entry order preserves the order of savings account, policy, enrollment and transaction records across the four savings sheets.",
                "Staff, Change history and Export information are reference-only. Current society details, login accounts and local history are retained.",
                "In the app choose Import from Excel. Review the errors, new/skipped counts and per-member totals before clicking Import records.",
                "Identical records are skipped. Conflicting records block the entire import. No existing record is silently updated or deleted.",
                "A complete safety backup is kept under BeforeImport. Continue keeping off-computer SQLite backups for complete recovery.",
                "Supported: .xlsx only. No formulas, macros, encrypted workbooks or arbitrary bank/spreadsheet layouts. Savings interest is not calculated."
            };
            for (var i = 0; i < lines.Length; i++) instructions.Cell(i + 1, 1).Value = lines[i];
            instructions.Column(1).Width = 115; instructions.Column(1).Style.Alignment.WrapText = true;
            instructions.Rows(1, lines.Length).Height = 40; instructions.Row(1).Style.Font.Bold = true;
            instructions.SheetView.FreezeRows(1);
            // Formatting empty rows protects leading zeros during normal text entry/paste-values.
            workbook.Worksheet("Members").Range("A2:I1001").Style.NumberFormat.Format = "@";
            foreach (var column in new[] { "D", "F", "G" }) workbook.Worksheet("Members").Range($"{column}2:{column}1001").Style.NumberFormat.Format = "yyyy-mm-dd";
            destination = Path.GetFullPath(destination);
            var staged = destination + $".{Guid.NewGuid():N}.tmp";
            try
            {
                using (var stream = new FileStream(staged, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                { workbook.SaveAs(stream); stream.Flush(true); }
                File.Move(staged, destination); // Never overwrite an existing workbook.
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public ExcelImportRead ReadImport(string source)
    {
        try
        {
            return ReadWorkbook(source, workbook => new WorkbookReader(workbook).Read());
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        {
            return new(null, [new("Workbook", error is LedgerException ? error.Message : "The workbook could not be read. Close Excel, check the file is an unencrypted .xlsx workbook, and try again. " + error.Message)]);
        }
    }

    private static T ReadWorkbook<T>(string source, Func<XLWorkbook, T> read)
    {
        if (!Path.GetExtension(source).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) throw new LedgerException("Choose an .xlsx workbook using the selected import format.");
        using var file = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > 25 * 1024 * 1024) throw new LedgerException("Workbook exceeds the 25 MB import limit.");
        using (var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true))
        {
            if (zip.Entries.Count > 5000 || zip.Entries.Sum(e => e.Length) > 256L * 1024 * 1024) throw new LedgerException("Workbook expands beyond the supported import size.");
            if (zip.Entries.Any(e => e.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase))) throw new LedgerException("Macro-enabled workbooks are not supported.");
        }
        file.Position = 0;
        using var workbook = new XLWorkbook(file);
        return read(workbook);
    }

    private sealed class WorkbookReader(XLWorkbook workbook)
    {
        private readonly List<ImportIssue> issues = [];
        private readonly HashSet<string> recognized = new(StringComparer.Ordinal);
        private readonly List<(int? Order, SavingsChange Change)> savingsChanges = [];
        private readonly Dictionary<Guid, long> savingsBalances = [];
        private readonly Dictionary<Guid, long> extraPrincipal = [];
        private int rowsRead;

        private List<T> ReadRows<T>(string name, string[] required, Func<Row, T> convert, bool requiredSheet = false)
        {
            var sheets = workbook.Worksheets.Where(s => s.Name == name ||
                s.Name.StartsWith(name + " ", StringComparison.Ordinal) && int.TryParse(s.Name[(name.Length + 1)..], out var page) && page >= 2)
                .OrderBy(s => s.Name == name ? 1 : int.Parse(s.Name[(name.Length + 1)..], CultureInfo.InvariantCulture)).ToArray();
            if (requiredSheet && sheets.Length == 0) issues.Add(new(name, "Required worksheet is missing."));
            var result = new List<T>();
            foreach (var sheet in sheets)
            {
                recognized.Add(sheet.Name);
                var headers = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var cell in sheet.Row(1).CellsUsed(XLCellsUsedOptions.Contents))
                {
                    var heading = cell.GetString().Trim();
                    if (!headers.TryAdd(heading, cell.Address.ColumnNumber)) issues.Add(new(sheet.Name, $"Duplicate column '{heading}'."));
                }
                var missing = required.Where(h => !headers.ContainsKey(h)).ToArray();
                if (missing.Length > 0) { issues.Add(new(sheet.Name, "Missing columns: " + string.Join(", ", missing))); continue; }
                var allowed = required.Concat(name == "Members"
                    ? new[] { "Internal ID", "Revision", "Membership start", "Membership end", "Frequency", "Billing basis" }
                    : new[] { "Internal member ID", "Entry order", "Interest calculation" }).ToHashSet(StringComparer.Ordinal);
                var extra = headers.Keys.Where(h => !allowed.Contains(h)).ToArray();
                if (extra.Length > 0) { issues.Add(new(sheet.Name, "Unknown columns: " + string.Join(", ", extra) + ". Use the unchanged export or template headers.")); continue; }
                foreach (var row in sheet.RowsUsed(XLCellsUsedOptions.Contents).Where(r => r.RowNumber() > 1))
                {
                    if (++rowsRead > 100000) throw new LedgerException("Workbook exceeds the 100,000 data-row import limit.");
                    var reader = new Row(sheet, row.RowNumber(), headers);
                    try { result.Add(convert(reader)); }
                    catch (Exception error) when (error is LedgerException or FormatException or OverflowException or ArgumentException)
                    { if (issues.Count < 200) issues.Add(new($"{sheet.Name}, row {row.RowNumber()}", error.Message)); }
                }
            }
            return result;
        }

        public ExcelImportRead Read()
        {
            var used = 0;
            foreach (var sheet in workbook.Worksheets)
            foreach (var cell in sheet.CellsUsed(XLCellsUsedOptions.Contents))
            {
                if (++used > 2000000) throw new LedgerException("Workbook exceeds the supported cell limit.");
                if (cell.HasFormula) throw new LedgerException($"{sheet.Name}, {cell.Address}: formulas are not imported. Paste values instead.");
                if (cell.DataType == XLDataType.Error) throw new LedgerException($"{sheet.Name}, {cell.Address}: fix the Excel error before importing.");
            }
            var information = ReadRows("Export information", ["Field", "Value"], r => (Field: r.Text("Field"), Value: r.Text("Value")));
            foreach (var item in information)
            {
                if (item.Field == "Workbook format" && item.Value != "CooperativeLedger.Excel/1") issues.Add(new("Export information", "Unsupported workbook format."));
                if (item.Field == "Schema version" && (!int.TryParse(item.Value, out var version) || version is < 1 or > SqliteLedgerStore.SchemaVersion)) issues.Add(new("Export information", "Unsupported ledger schema version."));
            }
            var members = ReadRows("Members", ["Member ID", "Full name", "Joining date"], r =>
            {
                var number = r.TextIdentifier("Member ID"); var joined = r.Date("Joining date");
                var id = r.Text("Internal ID") is { Length: > 0 } ? r.Id("Internal ID") : new Guid(SHA256.HashData(Encoding.UTF8.GetBytes("CooperativeLedger/Member/" + number.Trim().ToUpperInvariant())).AsSpan(0, 16));
                return new Member(id, number.Trim(), r.Text("Full name").Trim(), joined, r.OptionalInteger("Revision") ?? 1,
                    new(r.OptionalDate("Membership start") ?? joined, r.OptionalDate("Membership end"),
                        r.Enum<MembershipFrequency>("Frequency", MembershipFrequency.Yearly), r.Enum<BillingBasis>("Billing basis", BillingBasis.Calendar)));
            }, requiredSheet: true);
            Guid MemberLink(Row r)
            {
                var number = r.TextIdentifier("Member ID").Trim();
                var matching = members.Where(m => m.MemberId.Equals(number, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matching.Length != 1) throw new LedgerException("Member ID must identify one row in Members.");
                if (r.Text("Internal member ID").Length > 0 && r.Id("Internal member ID") != matching[0].Id) throw new LedgerException("Internal member ID does not match Member ID.");
                return matching[0].Id;
            }
            var fees = ReadRows("Fee policies", ["Policy ID", "Effective from", "Monthly INR", "Yearly INR", "Calendar due day", "Joining policy"],
                r => new FeePolicy(r.Id("Policy ID"), r.Date("Effective from"), r.Money("Monthly INR"), r.Money("Yearly INR"), r.Integer("Calendar due day"), r.Enum<JoiningChargeMode>("Joining policy")));
            var dues = ReadRows("Dues assessments", ["Assessment ID", "Member ID", "Policy ID", "Period start", "Period end", "Due date", "Assessed INR", "Calculation rules", "Posted at UTC"],
                r => new DuesAssessment(r.Id("Assessment ID"), MemberLink(r), r.Id("Policy ID"), r.Date("Period start"), r.Date("Period end"), r.Date("Due date"), r.Money("Assessed INR"), r.Text("Calculation rules"), r.Time("Posted at UTC")));
            var payments = ReadRows("Dues payments", ["Payment ID", "Assessment ID", "Received on", "Paid INR", "Reference", "Posted at UTC"],
                r => new DuesPayment(r.Id("Payment ID"), r.Id("Assessment ID"), r.Date("Received on"), r.Money("Paid INR"), r.Text("Reference"), r.Time("Posted at UTC")));
            var loans = ReadRows("Loans", ["Loan ID", "Member ID", "Reference", "Original principal INR", "Annual rate percent", "Approved on", "Disbursed on", "Repayment frequency", "Interest posting frequency", "First installment on", "Agreed installment INR", "Notes", "Calculation rules", "Recorded at UTC"],
                r => new LoanRecord(r.Id("Loan ID"), MemberLink(r), r.Text("Reference"), r.Money("Original principal INR"), r.Decimal("Annual rate percent"), r.Date("Approved on"), r.Date("Disbursed on"),
                    r.Enum<LoanFrequency>("Repayment frequency"), r.Enum<LoanFrequency>("Interest posting frequency"), r.OptionalDate("First installment on"), r.Text("Agreed installment INR").Length == 0 ? null : r.Money("Agreed installment INR"),
                    r.Text("Notes"), r.Text("Calculation rules") is "" or "Rules not configured" ? null : r.Text("Calculation rules"), r.Time("Recorded at UTC")));
            var allocations = ReadRows("Loan allocations", ["Payment ID", "Installment ID", "Interest INR", "Principal INR"],
                r => (Payment: r.Id("Payment ID"), Allocation: new LoanAllocation(r.Id("Installment ID"), r.Money("Interest INR"), r.Money("Principal INR"))));
            var loanEntries = ReadRows("Loan entries", ["Entry ID", "Loan ID", "Sequence", "Kind", "Effective date", "Amount INR", "Interest INR", "Principal INR", "Extra principal INR", "Receipt reference"], r =>
            {
                var id = r.Id("Entry ID"); extraPrincipal[id] = r.Money("Extra principal INR");
                return new LoanEntry(id, r.Id("Loan ID"), r.Integer("Sequence"), r.Enum<LoanEntryKind>("Kind"), r.Date("Effective date"),
                    r.Money("Amount INR"), r.Money("Interest INR"), r.Money("Principal INR"), allocations.Where(a => a.Payment == id).Select(a => a.Allocation).ToArray(), r.Text("Receipt reference"));
            });
            if (allocations.Any(a => !loanEntries.Any(e => e.Id == a.Payment && e.Kind == LoanEntryKind.Payment))) issues.Add(new("Loan allocations", "An allocation refers to a missing payment."));
            foreach (var entry in loanEntries)
                if (extraPrincipal[entry.Id] != entry.ExtraPrincipal * 100m) issues.Add(new("Loan entries", $"Extra principal INR does not reconcile for {entry.Id}."));

            void Savings(Row r, SavingsChange c) => savingsChanges.Add((r.OptionalInteger("Entry order"), c));
            var accounts = ReadRows("Savings accounts", ["Account ID", "Member ID", "Opened on", "Posted balance INR"], r =>
            {
                var a = new SavingsAccount(r.Id("Account ID"), MemberLink(r), r.Date("Opened on"));
                savingsBalances[a.Id] = r.Money("Posted balance INR"); Savings(r, new(Account: a)); return a;
            });
            var policies = ReadRows("Savings policies", ["Policy ID", "Scheme ID", "Scheme name", "Effective month", "Monthly INR", "Due day", "Annual rate percent"], r =>
            {
                var p = new SavingsPolicy(r.Id("Policy ID"), r.Id("Scheme ID"), r.Text("Scheme name"), r.Date("Effective month"), r.Money("Monthly INR"), r.Integer("Due day"), r.Decimal("Annual rate percent"));
                Savings(r, new(Policy: p)); return p;
            });
            var enrollments = ReadRows("Savings enrollments", ["Enrollment ID", "Account ID", "Scheme ID", "First contribution month"], r =>
            {
                var e = new SavingsEnrollment(r.Id("Enrollment ID"), r.Id("Account ID"), r.Id("Scheme ID"), r.Date("First contribution month"));
                Savings(r, new(Enrollment: e)); return e;
            });
            var savingAllocations = ReadRows("Savings allocations", ["Deposit ID", "Contribution month", "Policy ID", "Allocated INR"],
                r => (Deposit: r.Id("Deposit ID"), Allocation: new SavingsAllocation(r.Date("Contribution month"), r.Id("Policy ID"), r.Money("Allocated INR"))));
            var transactions = ReadRows("Savings transactions", ["Transaction ID", "Account ID", "Effective date", "Kind", "Amount INR", "Reference"], r =>
            {
                var id = r.Id("Transaction ID");
                var t = new SavingsTransaction(id, r.Id("Account ID"), r.Date("Effective date"), r.Enum<SavingsTransactionKind>("Kind"), r.Money("Amount INR"), r.Text("Reference"),
                    savingAllocations.Where(a => a.Deposit == id).Select(a => a.Allocation).ToArray());
                Savings(r, new(Transaction: t)); return t;
            });
            if (savingAllocations.Any(a => !transactions.Any(t => t.Id == a.Deposit && t.Kind == SavingsTransactionKind.Deposit))) issues.Add(new("Savings allocations", "An allocation refers to a missing deposit."));
            foreach (var sheet in workbook.Worksheets.Where(s => !recognized.Contains(s.Name)))
            {
                var ignored = new[] { "Staff", "Change history", "Import instructions" }.Any(n => sheet.Name == n || sheet.Name.StartsWith(n + " ", StringComparison.Ordinal) && int.TryParse(sheet.Name[(n.Length + 1)..], out _));
                if (!ignored && sheet.CellsUsed(XLCellsUsedOptions.Contents).Any()) issues.Add(new(sheet.Name, "Unknown worksheet. Use the app export or import template; no records from this sheet will be silently discarded."));
            }
            if (issues.Count > 0) return new(null, issues.AsReadOnly());
            IReadOnlyList<SavingsChange> changes;
            if (savingsChanges.Any(c => c.Order.HasValue))
            {
                if (savingsChanges.Any(c => !c.Order.HasValue) || !savingsChanges.Select(c => c.Order!.Value).Order().SequenceEqual(Enumerable.Range(1, savingsChanges.Count)))
                    throw new LedgerException("Savings Entry order must contain each number from 1 to the total number of savings records exactly once, across all four sheets.");
                changes = savingsChanges.OrderBy(c => c.Order).Select(c => c.Change).ToArray();
            }
            else changes = LegacySavingsOrder(accounts, policies, enrollments, transactions);
            var book = new SavingsBook(changes);
            foreach (var a in accounts)
                if (book.BalancePaise(a.Id, DateOnly.MaxValue) != savingsBalances[a.Id]) issues.Add(new("Savings accounts", $"Posted balance INR does not reconcile with transactions for account {a.Id}. Opening balances cannot be imported as deposits."));
            var snapshot = new ExportSnapshot(information.FirstOrDefault(i => i.Field == "Society").Value ?? "", DateTimeOffset.UtcNow,
                members, [], [], fees, dues, payments, loans, loanEntries, changes);
            return new(snapshot, issues.AsReadOnly());
        }

        private static IReadOnlyList<SavingsChange> LegacySavingsOrder(IReadOnlyList<SavingsAccount> accounts, IReadOnlyList<SavingsPolicy> policies,
            IReadOnlyList<SavingsEnrollment> enrollments, IReadOnlyList<SavingsTransaction> transactions)
        {
            // Older exports grouped record types without a journal sequence. Recorded
            // allocations distinguish receipts before assignment from those after it.
            var result = new List<SavingsChange>();
            result.AddRange(policies.OrderBy(p => p.SchemeId).ThenBy(p => p.EffectiveMonth).Select(p => new SavingsChange(Policy: p)));
            foreach (var account in accounts)
            {
                result.Add(new(Account: account));
                var assigned = enrollments.Where(e => e.AccountId == account.Id).ToArray();
                if (assigned.Length > 1) throw new LedgerException("Savings enrollments: duplicate assignment for an account.");
                var enrollment = assigned.SingleOrDefault();
                var entries = transactions.Where(t => t.AccountId == account.Id).ToArray();
                var inserted = false;
                foreach (var entry in entries)
                {
                    if (!inserted && enrollment is not null && entry.Allocations.Count > 0) { result.Add(new(Enrollment: enrollment)); inserted = true; }
                    result.Add(new(Transaction: entry));
                }
                if (!inserted && enrollment is not null) result.Add(new(Enrollment: enrollment));
            }
            if (transactions.Any(t => !accounts.Any(a => a.Id == t.AccountId)) || enrollments.Any(e => !accounts.Any(a => a.Id == e.AccountId)))
                throw new LedgerException("Savings: a transaction or enrollment refers to a missing account.");
            return result;
        }
    }

    private sealed class Row(IXLWorksheet sheet, int number, IReadOnlyDictionary<string, int> columns)
    {
        private IXLCell? Cell(string name) => columns.TryGetValue(name, out var column) ? sheet.Cell(number, column) : null;
        public string Text(string name)
        {
            var cell = Cell(name);
            if (cell is null || cell.IsEmpty()) return "";
            return cell.DataType == XLDataType.Number ? cell.GetDouble().ToString("R", CultureInfo.InvariantCulture) : cell.GetString();
        }
        public string TextIdentifier(string name)
        {
            var cell = Cell(name);
            if (cell is null || cell.DataType != XLDataType.Text) throw new LedgerException($"{name}: use a Text cell to preserve leading zeros. Re-enter the original ID if Excel has removed zeros.");
            return cell.GetString();
        }
        public Guid Id(string name) => Guid.TryParse(Text(name), out var id) && id != Guid.Empty ? id : throw new LedgerException($"{name}: keep the complete exported ID.");
        public decimal Decimal(string name) => decimal.TryParse(Text(name), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value : throw new LedgerException($"{name}: enter a plain number without currency symbols or thousands separators.");
        public long Money(string name)
        {
            var value = Decimal(name);
            if (value < 0 || value > 1_000_000_000m || decimal.Round(value, 2) != value) throw new LedgerException($"{name}: use a non-negative amount up to INR 1,000,000,000 with at most two decimal places.");
            return checked((long)(value * 100));
        }
        public int Integer(string name) => int.TryParse(Text(name), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : throw new LedgerException($"{name}: enter a whole number.");
        public int? OptionalInteger(string name) => Text(name).Length == 0 ? null : Integer(name);
        public DateOnly Date(string name)
        {
            var cell = Cell(name);
            if (cell?.DataType == XLDataType.DateTime)
            {
                var date = cell.GetDateTime();
                if (date.TimeOfDay != TimeSpan.Zero) throw new LedgerException($"{name}: enter a date without a time.");
                return DateOnly.FromDateTime(date);
            }
            return DateOnly.TryParseExact(Text(name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
                ? result : throw new LedgerException($"{name}: use yyyy-MM-dd or an Excel date cell.");
        }
        public DateOnly? OptionalDate(string name) => Text(name).Length == 0 ? null : Date(name);
        public DateTimeOffset Time(string name) => DateTimeOffset.TryParseExact(Text(name), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value.ToUniversalTime() : throw new LedgerException($"{name}: keep the exported ISO timestamp, including its timezone.");
        public T Enum<T>(string name, T? fallback = null) where T : struct, Enum
        {
            if (Text(name).Length == 0 && fallback.HasValue) return fallback.Value;
            return System.Enum.TryParse<T>(Text(name), ignoreCase: false, out var value) && System.Enum.IsDefined(value) && !int.TryParse(Text(name), out _)
                ? value : throw new LedgerException($"{name}: use one of {string.Join(", ", System.Enum.GetNames<T>())}.");
        }
    }
}
