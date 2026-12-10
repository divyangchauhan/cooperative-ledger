using System.Globalization;
using System.Text.Json;
using CooperativeLedger.Application;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Infrastructure;

public sealed partial class SqliteLedgerStore
{
    public string ImportRecords(ExportSnapshot records, string expectedFingerprint, AuditEntry audit)
    {
        ExcelImportRules.Validate(records);
        var folder = Path.Combine(Path.GetDirectoryName(databasePath)!, "BeforeImport");
        Directory.CreateDirectory(folder);
        var backup = Path.Combine(folder, $"ledger-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.sqlite");
        // Copy committed data before opening the write transaction. A changed snapshot is
        // rejected inside that transaction, including changes made by another store instance.
        using (var source = Open())
        using (var target = OpenFile(backup, SqliteOpenMode.ReadWriteCreate)) source.BackupDatabase(target);
        Write((db, transaction) =>
        {
            if (ExcelImportRules.Fingerprint(ReadExport(db, transaction, audit.RecordedAt)) != expectedFingerprint)
                throw new LedgerException("The ledger changed after preview. Nothing was imported. Review the workbook again.");
            using (var clear = Command(db, """
                DELETE FROM savings_entries;
                DELETE FROM loan_entries;
                DELETE FROM dues_payments;
                DELETE FROM dues_assessments;
                DELETE FROM loans;
                DELETE FROM fee_policies;
                DELETE FROM members;
                """, transaction)) clear.ExecuteNonQuery();

            void Insert(string table, params (string Column, object? Value)[] fields)
            {
                var sql = $"INSERT INTO {table} ({string.Join(',', fields.Select(f => f.Column))}) VALUES ({string.Join(',', fields.Select((_, i) => "$p" + i))})";
                using var command = Command(db, sql, transaction, fields.Select((f, i) => ("$p" + i, f.Value ?? DBNull.Value)).ToArray());
                command.ExecuteNonQuery();
            }
            foreach (var m in records.Members) Insert("members", ("id", m.Id.ToString()), ("member_id", m.MemberId), ("member_key", Key(m.MemberId)),
                ("full_name", m.FullName), ("joining_date", Date(m.JoiningDate)), ("revision", m.Revision), ("membership_start", Date(m.Terms.StartDate)),
                ("membership_end", m.Terms.EndDate is { } end ? Date(end) : null), ("frequency", m.Terms.Frequency.ToString()), ("billing_basis", m.Terms.Basis.ToString()));
            foreach (var f in records.Fees ?? []) Insert("fee_policies", ("id", f.Id.ToString()), ("effective_from", Date(f.EffectiveFrom)),
                ("monthly_paise", f.MonthlyPaise), ("yearly_paise", f.YearlyPaise), ("due_day", f.DueDay), ("joining_mode", f.JoiningMode.ToString()));
            foreach (var a in records.Assessments ?? []) Insert("dues_assessments", ("id", a.Id.ToString()), ("member_id", a.MemberId.ToString()),
                ("policy_id", a.PolicyId.ToString()), ("period_start", Date(a.PeriodStart)), ("period_end", Date(a.PeriodEnd)), ("due_date", Date(a.DueDate)),
                ("amount_paise", a.AmountPaise), ("calculation", a.Calculation), ("posted_at", a.PostedAt.ToString("O")));
            foreach (var p in records.Payments ?? []) Insert("dues_payments", ("id", p.Id.ToString()), ("assessment_id", p.AssessmentId.ToString()),
                ("received_on", Date(p.ReceivedOn)), ("amount_paise", p.AmountPaise), ("reference", p.Reference), ("posted_at", p.PostedAt.ToString("O")));
            foreach (var l in records.Loans ?? []) Insert("loans", ("id", l.Id.ToString()), ("member_id", l.MemberId.ToString()), ("reference", l.Reference),
                ("reference_key", Key(l.Reference)), ("principal_paise", l.OriginalPrincipalPaise), ("annual_rate", l.AnnualRatePercent.ToString(CultureInfo.InvariantCulture)),
                ("approved_on", Date(l.ApprovedOn)), ("disbursed_on", Date(l.DisbursedOn)), ("repayment_frequency", l.RepaymentFrequency.ToString()),
                ("interest_frequency", l.InterestPostingFrequency.ToString()), ("first_installment_on", l.FirstInstallmentOn is { } first ? Date(first) : null),
                ("installment_paise", l.AgreedInstallmentPaise), ("notes", l.Notes), ("rules_version", l.CalculationRulesVersion), ("recorded_at", l.RecordedAt.ToString("O")));
            foreach (var e in records.LoanEntries ?? []) Insert("loan_entries", ("id", e.Id.ToString()), ("loan_id", e.LoanId.ToString()), ("sequence", e.Sequence), ("payload", JsonSerializer.Serialize(e)));
            var sequence = 0;
            foreach (var c in records.Savings ?? []) Insert("savings_entries", ("sequence", ++sequence), ("id", c.Id.ToString()), ("payload", JsonSerializer.Serialize(c)));
            InsertAudit(db, transaction, audit);
        });
        return backup;
    }
}
