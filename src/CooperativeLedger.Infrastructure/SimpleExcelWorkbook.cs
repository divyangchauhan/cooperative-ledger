using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Infrastructure;

public sealed partial class ExcelLedgerExporter
{
    private static readonly (string Name, string[] Headers)[] SimpleSheets =
    [
        ("Members", ["Member ID *", "Full name *", "Joining date *", "Membership start", "Membership end", "Membership frequency", "Billing basis"]),
        ("Loans", ["Loan reference *", "Member ID *", "Disbursed on *", "Loan amount INR *", "Annual rate % *", "Agreed EMI INR *", "First EMI date *", "Approved on", "Notes"]),
        ("Loan payments", ["Loan reference *", "Payment date *", "Amount paid INR *", "Receipt reference"]),
        ("Savings deposits", ["Member ID *", "Deposit date *", "Amount INR *", "Receipt reference"]),
        ("Savings withdrawals", ["Member ID *", "Withdrawal date *", "Amount INR *", "Payment reference"])
    ];

    public SimpleWorkbookRead ReadSimpleImport(string source)
    {
        try { return ReadWorkbook(source, ReadSimpleWorkbook); }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        { return new(null, [new("Workbook", error is LedgerException ? error.Message : "The simplified workbook could not be read. " + error.Message)]); }
    }

    private static SimpleWorkbookRead ReadSimpleWorkbook(XLWorkbook workbook)
    {
        var issues = new List<ImportIssue>();
        var recognized = SimpleSheets.Select(s => s.Name).Append("Guide").ToHashSet(StringComparer.Ordinal);
        var used = 0; var rowsRead = 0;
        foreach (var sheet in workbook.Worksheets)
        {
            if (!recognized.Contains(sheet.Name) && sheet.CellsUsed(XLCellsUsedOptions.Contents).Any()) issues.Add(new(sheet.Name, "Unknown sheet. Choose Import using export template for an app export, or use the unchanged simplified template."));
            foreach (var cell in sheet.CellsUsed(XLCellsUsedOptions.Contents))
            {
                if (++used > 2_000_000) throw new LedgerException("Workbook exceeds the supported cell limit.");
                if (cell.HasFormula || cell.DataType == XLDataType.Error) throw new LedgerException($"{sheet.Name}, {cell.Address}: paste values, not formulas or Excel errors.");
            }
        }
        if (workbook.TryGetWorksheet("Guide", out var guide))
            foreach (var row in guide.RowsUsed(XLCellsUsedOptions.Contents).Where(r => r.Cell(2).GetString() == "Format version"))
                if (row.Cell(3).GetString() is not ("CooperativeLedger.Simple/1" or "CooperativeLedger.Simple/1 draft"))
                    issues.Add(new("Guide", "Unsupported simplified workbook version."));
        List<T> Rows<T>(string name, Func<Row, string, T> convert)
        {
            var result = new List<T>();
            if (!workbook.TryGetWorksheet(name, out var sheet))
            { if (name == "Members") issues.Add(new(name, "The Members sheet is required.")); return result; }
            var expected = SimpleSheets.Single(s => s.Name == name).Headers;
            var headers = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var cell in sheet.Row(7).CellsUsed(XLCellsUsedOptions.Contents))
                if (!headers.TryAdd(cell.GetString().Trim(), cell.Address.ColumnNumber)) issues.Add(new(name, "Duplicate header in row 7."));
            if (!headers.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(expected))
            { issues.Add(new(name, "Keep the simplified template headers in row 7. This file may use the export format.")); return result; }
            foreach (var row in sheet.RowsUsed(XLCellsUsedOptions.Contents).Where(r => r.RowNumber() >= 8))
            {
                if (++rowsRead > 100000) throw new LedgerException("Workbook exceeds the 100,000 data-row import limit.");
                var location = $"{name}, row {row.RowNumber()}";
                if (row.CellsUsed(XLCellsUsedOptions.Contents).Any(c => !headers.Values.Contains(c.Address.ColumnNumber)))
                { issues.Add(new(location, "Data appears outside the template columns.")); continue; }
                try { result.Add(convert(new Row(sheet, row.RowNumber(), headers), location)); }
                catch (Exception error) when (error is LedgerException or ArgumentException or OverflowException or FormatException)
                { if (issues.Count < 200) issues.Add(new(location, error.Message)); }
            }
            return result;
        }
        static string Identifier(Row r, string field)
        {
            var value = r.TextIdentifier(field).Trim();
            if (value.Length == 0 || value.Length > 80 || value.Any(char.IsControl)) throw new LedgerException(field + ": enter an identifier up to 80 characters.");
            return value;
        }
        static long Positive(Row r, string field) => r.Money(field) is > 0 and var value ? value : throw new LedgerException(field + ": enter a positive amount.");
        static string Reference(Row r, string field)
        {
            var text = r.Text(field).Trim();
            if (text.Length > 200 || text.Any(char.IsControl)) throw new LedgerException(field + ": use at most 200 characters without control characters.");
            return text;
        }
        var members = Rows("Members", (r, where) =>
        {
            var joined = r.Date("Joining date *");
            return new SimpleMember(where, Identifier(r, "Member ID *"), r.Text("Full name *"), joined,
                new(r.OptionalDate("Membership start") ?? joined, r.OptionalDate("Membership end"),
                    r.Enum<MembershipFrequency>("Membership frequency", MembershipFrequency.Yearly), r.Enum<BillingBasis>("Billing basis", BillingBasis.Calendar)));
        });
        var loans = Rows("Loans", (r, where) => new SimpleLoan(where, Identifier(r, "Loan reference *"), Identifier(r, "Member ID *"), r.Date("Disbursed on *"),
            Positive(r, "Loan amount INR *"), r.Decimal("Annual rate % *"), Positive(r, "Agreed EMI INR *"), r.Date("First EMI date *"), r.OptionalDate("Approved on"), r.Text("Notes")));
        var payments = Rows("Loan payments", (r, where) => new SimplePayment(where, Identifier(r, "Loan reference *"), r.Date("Payment date *"), Positive(r, "Amount paid INR *"), Reference(r, "Receipt reference")));
        var savings = Rows("Savings deposits", (r, where) => new SimpleSavings(where, Identifier(r, "Member ID *"), r.Date("Deposit date *"), Positive(r, "Amount INR *"), Reference(r, "Receipt reference"), SavingsTransactionKind.Deposit));
        savings.AddRange(Rows("Savings withdrawals", (r, where) => new SimpleSavings(where, Identifier(r, "Member ID *"), r.Date("Withdrawal date *"), Positive(r, "Amount INR *"), Reference(r, "Payment reference"), SavingsTransactionKind.Withdrawal)));
        return new(issues.Count == 0 ? new(members, loans, payments, savings) : null, issues.AsReadOnly());
    }

    public void SaveSimpleTemplate(string destination)
    {
        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = "Arial"; workbook.Style.Font.FontSize = 10;
        foreach (var spec in SimpleSheets)
        {
            var sheet = workbook.AddWorksheet(spec.Name); sheet.ShowGridLines = false;
            sheet.Cell("B2").Value = spec.Name; sheet.Cell("B2").Style.Font.SetBold().Font.FontSize = 14;
            sheet.Cell("B3").Value = spec.Name;
            sheet.Cell("B5").Value = spec.Name == "Loans" ? "Monthly EMI loans. Enter annual rate as 12 for 12%. Keep the agreed EMI and first due date."
                : "Required columns have *. Start in row 8. Enter actual records. See Guide for examples and import steps.";
            sheet.Cell("B5").Style.Font.Italic = true;
            var last = spec.Headers.Length + 1; var bottom = spec.Name is "Members" or "Loans" ? 107 : 507;
            for (var i = 0; i < spec.Headers.Length; i++)
            {
                var column = i + 2; var header = spec.Headers[i];
                sheet.Cell(7, column).Value = header; sheet.Column(column).Width = header is "Full name *" or "Notes" ? 32 : 24;
                var cells = sheet.Range(8, column, bottom, column);
                cells.Style.NumberFormat.Format = header.Contains("date", StringComparison.OrdinalIgnoreCase) || header.EndsWith(" on *") || header == "Approved on" || header is "Membership start" or "Membership end" ? "yyyy-mm-dd"
                    : header.Contains("INR") ? "#,##0.00" : header == "Annual rate % *" ? "0.####" : "@";
                cells.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF8E5"); cells.Style.Font.FontColor = XLColor.Blue;
            }
            sheet.Column(1).Width = 2; sheet.Row(7).Height = 28; sheet.Range(7, 2, 7, last).Style.Font.Bold = true;
            sheet.Range(7, 2, 7, last).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
            sheet.Range(7, 2, 7, last).Style.Alignment.SetWrapText().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            sheet.Range(2, 2, 2, last).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            sheet.SheetView.Freeze(7, 2);
        }
        var membersSheet = workbook.Worksheet("Members");
        membersSheet.Range("G8:G107").CreateDataValidation().List("\"Monthly,Yearly\"");
        membersSheet.Range("H8:H107").CreateDataValidation().List("\"Calendar,Anniversary\"");
        var guide = workbook.AddWorksheet("Guide"); guide.ShowGridLines = false; guide.Column(1).Width = 2; guide.Column(2).Width = 27; guide.Column(3).Width = 110;
        guide.Cell("B2").Value = "Simple import guide"; guide.Cell("B2").Style.Font.SetBold().Font.FontSize = 14; guide.Cell("B3").Value = "Guide";
        string[][] lines =
        [
            ["Import", "Choose Import using simplified template. Review missing dates, savings policy choices and interest month-end, then check the calculated preview."],
            ["Required fields", "Keep headers in row 7. Enter records from row 8. * marks required fields. Blank sheets contain no records."],
            ["Identifiers", "Keep Member IDs and loan references as Text, including zeros. A loan reference identifies one loan. Payment rows link to that reference."],
            ["Dates and amounts", "Use yyyy-MM-dd or Excel date cells. Enter positive INR amounts to two decimal places. Enter annual rate as 12 for 12%, not 0.12."],
            ["Membership", "Blank membership start uses joining date. Defaults are Yearly and Calendar. Blank membership end means ongoing."],
            ["Loan terms", "Monthly repayment and posting only. The approved policy needs the first EMI on the first of the month after disbursement. Enter agreed terms, not calculated balances."],
            ["Missing approval date", "Leave it blank if unknown while preparing the workbook. Enter the actual date in the app before preview."],
            ["Receipts", "Enter the total actually paid, including partial and extra payments. The app calculates interest and principal allocations."],
            ["Savings setup", "In the app, supply new account opening dates. Choose a shared policy and first full contribution month, or explicitly choose balance only."],
            ["Same-day savings", "If a member has deposits and withdrawals on one date, choose their actual order in the app. No order is inferred between the two sheets."],
            ["Calculation cutoff", "Interest closes through your chosen completed month. Include all receipts for those months first. Later backdated receipts cannot be inserted into closed months."],
            ["References and repeats", "Exact repeat imports skip receipts. Use distinct references for separate payments with the same date and amount. Changed references or amounts need review, not blind reimport."],
            ["Limits", "No formulas or opening balances. Savings interest remains uncredited until its rules are approved. Membership dues are not created from this workbook."],
            ["Example member", "Synthetic example only: 0012, Meera Shah, joining date 2024-01-01."],
            ["Example loan", "LN-001, member 0012, approved/disbursed 2026-01-01, INR 100000, annual rate 12, EMI INR 5000, first EMI 2026-02-01."],
            ["Example receipt", "LN-001, payment date 2026-02-10, amount INR 5000, reference R-1048."],
            ["Example savings", "Member 0012 deposits INR 1000 on 2026-01-10, reference S-001. Withdraws INR 250 on 2026-01-20, reference W-001."],
            ["Format version", "CooperativeLedger.Simple/1"]
        ];
        for (var i = 0; i < lines.Length; i++) { guide.Cell(i + 5, 2).Value = lines[i][0]; guide.Cell(i + 5, 3).Value = lines[i][1]; guide.Row(i + 5).Height = 34; }
        guide.Range(5, 2, lines.Length + 4, 3).Style.Alignment.WrapText = true;
        guide.Range(5, 2, lines.Length + 4, 2).Style.Font.Bold = true;
        var staged = Path.GetFullPath(destination) + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var file = new FileStream(staged, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None)) { workbook.SaveAs(file); file.Flush(true); }
            File.Move(staged, Path.GetFullPath(destination));
        }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }
}
