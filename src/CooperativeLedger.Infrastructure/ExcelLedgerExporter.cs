using ClosedXML.Excel;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Infrastructure;

public sealed class ExcelLedgerExporter(int maximumDataRowsPerSheet = 1_048_575) : ILedgerExporter
{
    public void Export(ExportSnapshot snapshot, string destination)
    {
        if (maximumDataRowsPerSheet is < 1 or > 1_048_575) throw new ArgumentOutOfRangeException(nameof(maximumDataRowsPerSheet));
        destination = Path.GetFullPath(destination);
        if (File.Exists(destination)) throw new LedgerException("Choose a new export filename. Existing files are preserved.");
        var temporary = destination + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using var workbook = new XLWorkbook();
            AddSheets(workbook, "Export information", ["Field", "Value"],
            [
                ["Society", snapshot.SocietyName], ["Exported at UTC", snapshot.ExportedAt.ToString("O")],
                ["Schema version", SqliteLedgerStore.SchemaVersion.ToString()], ["Member count", snapshot.Members.Count.ToString()],
                ["Staff count", snapshot.Staff.Count.ToString()], ["History count", snapshot.History.Count.ToString()],
                ["Contents", "All business records implemented in this release. Billing and loans are not yet implemented."],
                ["Recovery", "Use a SQLite backup to restore the application, including account credentials. Excel is a readable export."],
                ["Dates", "Joining dates use yyyy-MM-dd. History timestamps use UTC."],
                ["Credentials", "Password hashes and salts are excluded."]
            ]);
            AddSheets(workbook, "Members", ["Internal ID", "Member ID", "Full name", "Joining date", "Revision"],
                snapshot.Members.Select(m => new[] { m.Id.ToString(), m.MemberId, m.FullName, m.JoiningDate.ToString("yyyy-MM-dd"), m.Revision.ToString() }));
            AddSheets(workbook, "Staff", ["Internal ID", "Username", "Role"],
                snapshot.Staff.Select(s => new[] { s.Id.ToString(), s.Username, s.Role.ToString() }));
            AddSheets(workbook, "Change history", ["Record ID", "Recorded at UTC", "Operator", "Action", "Details"],
                snapshot.History.Select(h => new[] { h.Id.ToString(), h.RecordedAt.ToString("O"), h.Actor, h.Action, h.Details }));
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                workbook.SaveAs(stream);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, destination);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private void AddSheets(XLWorkbook workbook, string name, string[] headings, IEnumerable<string[]> records)
    {
        IXLWorksheet? sheet = null;
        var page = 0;
        var row = maximumDataRowsPerSheet + 2;
        void StartSheet()
        {
            page++;
            sheet = workbook.Worksheets.Add(page == 1 ? name : $"{name} {page}");
            sheet.Style.Font.FontName = "Arial";
            for (var col = 0; col < headings.Length; col++) sheet.Cell(1, col + 1).Value = headings[col];
            var header = sheet.Range(1, 1, 1, headings.Length);
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#183c34");
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns(1, headings.Length).Width = 25;
            sheet.Column(headings.Length).Width = 60;
            sheet.PageSetup.SetRowsToRepeatAtTop(1, 1);
            sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
            sheet.PageSetup.PagesWide = 1;
            row = 2;
        }
        StartSheet();
        foreach (var record in records)
        {
            if (row > maximumDataRowsPerSheet + 1) StartSheet();
            for (var col = 0; col < record.Length; col++)
            {
                var cell = sheet!.Cell(row, col + 1);
                // Explicit text values preserve leading zeros and never interpret input as a formula.
                cell.Style.NumberFormat.Format = "@";
                cell.Value = record[col];
            }
            row++;
        }
        foreach (var part in workbook.Worksheets.Where(s => s.Name == name || s.Name.StartsWith(name + " ", StringComparison.Ordinal)))
            part.RangeUsed()?.SetAutoFilter();
    }
}
