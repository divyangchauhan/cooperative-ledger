using System.Globalization;
using System.Text.Json;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Infrastructure;

public sealed partial class SqliteLedgerStore
{
    private static void UpgradeToCurrent(SqliteConnection db)
    {
        if (Convert.ToInt64(Scalar(db, "PRAGMA user_version")) == 1) Upgrade(db);
        if (Convert.ToInt64(Scalar(db, "PRAGMA user_version")) == 2) UpgradeLoanRegister(db);
        if (Convert.ToInt64(Scalar(db, "PRAGMA user_version")) != 3) { UpgradeSavings(db); return; }
        using var transaction = db.BeginTransaction();
        using var command = Command(db, """
            CREATE TABLE loan_entries (
                id TEXT PRIMARY KEY, loan_id TEXT NOT NULL REFERENCES loans(id), sequence INTEGER NOT NULL,
                payload TEXT NOT NULL, UNIQUE(loan_id,sequence));
            PRAGMA user_version=4;
            """, transaction);
        command.ExecuteNonQuery(); transaction.Commit();
        UpgradeSavings(db);
    }
    private static void UpgradeLoanRegister(SqliteConnection db)
    {
        if (Convert.ToInt64(Scalar(db, "PRAGMA user_version")) != 2) return;
        using var transaction = db.BeginTransaction();
        using var command = Command(db, """
            CREATE TABLE loans (
                id TEXT PRIMARY KEY, member_id TEXT NOT NULL REFERENCES members(id),
                reference TEXT NOT NULL, reference_key TEXT NOT NULL UNIQUE,
                principal_paise INTEGER NOT NULL CHECK(principal_paise>0), annual_rate TEXT NOT NULL,
                approved_on TEXT NOT NULL, disbursed_on TEXT NOT NULL,
                repayment_frequency TEXT NOT NULL CHECK(repayment_frequency IN ('Monthly','Yearly')),
                interest_frequency TEXT NOT NULL CHECK(interest_frequency IN ('Monthly','Yearly')),
                first_installment_on TEXT, installment_paise INTEGER,
                notes TEXT NOT NULL, rules_version TEXT, recorded_at TEXT NOT NULL);
            CREATE INDEX ix_loans_member ON loans(member_id);
            PRAGMA user_version=3;
            """, transaction);
        command.ExecuteNonQuery(); transaction.Commit();
    }

    public IReadOnlyList<LoanRecord> GetLoans() { using var db = Open(); return ReadLoans(db); }
    private static List<LoanRecord> ReadLoans(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, """
            SELECT id,member_id,reference,principal_paise,annual_rate,approved_on,disbursed_on,
                repayment_frequency,interest_frequency,first_installment_on,installment_paise,notes,rules_version,recorded_at
            FROM loans ORDER BY disbursed_on,id
            """, transaction);
        using var reader = command.ExecuteReader();
        var result = new List<LoanRecord>();
        while (reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)), reader.GetString(2),
            reader.GetInt64(3), decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), ReadDate(reader.GetString(5)),
            ReadDate(reader.GetString(6)), Enum.Parse<LoanFrequency>(reader.GetString(7)), Enum.Parse<LoanFrequency>(reader.GetString(8)),
            reader.IsDBNull(9) ? null : ReadDate(reader.GetString(9)), reader.IsDBNull(10) ? null : reader.GetInt64(10),
            reader.GetString(11), reader.IsDBNull(12) ? null : reader.GetString(12), ParseTime(reader.GetString(13))));
        return result;
    }

    public LoanRecord AddLoan(LoanRecord loan, AuditEntry audit)
    {
        loan.Validate();
        var result = loan;
        Write((db, transaction) =>
        {
            var loans = ReadLoans(db, transaction);
            var existing = loans.SingleOrDefault(l => l.Id == loan.Id);
            if (existing is not null)
            {
                if ((existing with { RecordedAt = loan.RecordedAt }) != loan)
                    throw new LedgerException("This loan request was already used for different details.");
                result = existing; return;
            }
            if (loans.Any(l => Key(l.Reference) == Key(loan.Reference)))
                throw new LedgerException("That loan reference is already in use.");
            using var command = Command(db, """
                INSERT INTO loans VALUES($id,$member,$reference,$key,$principal,$rate,$approved,$disbursed,
                    $repayment,$interest,$first,$amount,$notes,$rules,$recorded)
                """, transaction, ("$id", loan.Id.ToString()), ("$member", loan.MemberId.ToString()),
                ("$reference", loan.Reference), ("$key", Key(loan.Reference)), ("$principal", loan.OriginalPrincipalPaise),
                ("$rate", loan.AnnualRatePercent.ToString(CultureInfo.InvariantCulture)), ("$approved", Date(loan.ApprovedOn)),
                ("$disbursed", Date(loan.DisbursedOn)), ("$repayment", loan.RepaymentFrequency.ToString()),
                ("$interest", loan.InterestPostingFrequency.ToString()), ("$first", loan.FirstInstallmentOn is {} first ? Date(first) : DBNull.Value),
                ("$amount", loan.AgreedInstallmentPaise is {} amount ? amount : DBNull.Value), ("$notes", loan.Notes),
                ("$rules", loan.CalculationRulesVersion is {} rules ? rules : DBNull.Value), ("$recorded", loan.RecordedAt.ToString("O")));
            command.ExecuteNonQuery(); InsertAudit(db, transaction, audit);
        });
        return result;
    }

    private static void ValidateLoans(SqliteConnection db)
    {
        foreach (var loan in ReadLoans(db)) loan.Validate();
        using var command = Command(db, "SELECT reference,reference_key FROM loans");
        using var reader = command.ExecuteReader();
        while (reader.Read())
            if (Key(reader.GetString(0)) != reader.GetString(1)) throw new LedgerException("The database contains an invalid loan reference.");
    }

    public void EnableLoanCalculations(Guid loanId, AuditEntry audit) => Write((db, transaction) =>
    {
        var loan = ReadLoans(db, transaction).Single(l => l.Id == loanId);
        if (loan.CalculationRulesVersion == MonthlyLoans.Policy) return;
        MonthlyLoans.ValidateTerms(loan);
        using var command = Command(db, "UPDATE loans SET rules_version=$rules WHERE id=$id", transaction,
            ("$rules", MonthlyLoans.Policy), ("$id", loanId.ToString()));
        command.ExecuteNonQuery(); InsertAudit(db, transaction, audit);
    });
    public IReadOnlyList<LoanEntry> GetLoanEntries(Guid loanId)
    { using var db = Open(); return ReadLoanEntries(db).Where(e => e.LoanId == loanId).ToArray(); }
    private static List<LoanEntry> ReadLoanEntries(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, "SELECT id,loan_id,sequence,payload FROM loan_entries ORDER BY loan_id,sequence", transaction);
        using var reader = command.ExecuteReader(); var result = new List<LoanEntry>();
        while (reader.Read())
        {
            LoanEntry entry;
            try { entry = JsonSerializer.Deserialize<LoanEntry>(reader.GetString(3)) ?? throw new LedgerException("Invalid loan entry."); }
            catch (JsonException) { throw new LedgerException("The database contains an unreadable loan entry."); }
            if (entry.Id.ToString() != reader.GetString(0) || entry.LoanId.ToString() != reader.GetString(1) || entry.Sequence != reader.GetInt32(2)
                || entry.Allocations is null || entry.Reference is null || entry.Allocations.Any(a => a is null || a.InstallmentId == Guid.Empty
                    || a.InterestPaise < 0 || a.PrincipalPaise < 0)) throw new LedgerException("Invalid loan entry identity or allocation.");
            result.Add(entry);
        }
        return result;
    }
    public void AppendLoanEntries(Guid loanId, int expectedCount, IReadOnlyList<LoanEntry> entries, AuditEntry audit) => Write((db, transaction) =>
    {
        var loan = ReadLoans(db, transaction).Single(l => l.Id == loanId);
        if (loan.CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException("Enable this loan's calculation policy first.");
        var existing = ReadLoanEntries(db, transaction).Where(e => e.LoanId == loanId).ToArray();
        if (existing.Length != expectedCount) throw new LedgerException("The loan changed. Refresh before trying again.");
        if (entries.Count == 0) return;
        MonthlyLoans.ValidateHistory(loan, existing.Concat(entries).ToArray());
        foreach (var entry in entries)
        {
            using var command = Command(db, "INSERT INTO loan_entries VALUES($id,$loan,$sequence,$payload)", transaction,
                ("$id", entry.Id.ToString()), ("$loan", loanId.ToString()), ("$sequence", entry.Sequence), ("$payload", JsonSerializer.Serialize(entry)));
            command.ExecuteNonQuery();
        }
        InsertAudit(db, transaction, audit);
    });
    private static void ValidateLoanEntries(SqliteConnection db)
    {
        var all = ReadLoanEntries(db);
        foreach (var loan in ReadLoans(db))
        {
            var entries = all.Where(e => e.LoanId == loan.Id).ToArray();
            if (entries.Length == 0) continue;
            if (loan.CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException("Loan entries have no supported calculation policy.");
            MonthlyLoans.ValidateHistory(loan, entries);
        }
    }
}
