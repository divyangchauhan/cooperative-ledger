using System.Globalization;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Infrastructure;

public sealed partial class SqliteLedgerStore
{
    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateOnly ReadDate(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static void Upgrade(SqliteConnection db)
    {
        using var transaction = db.BeginTransaction();
        using var command = Command(db, """
            ALTER TABLE members ADD COLUMN membership_start TEXT NOT NULL DEFAULT '0001-01-01';
            ALTER TABLE members ADD COLUMN membership_end TEXT;
            ALTER TABLE members ADD COLUMN frequency TEXT NOT NULL DEFAULT 'Monthly' CHECK(frequency IN ('Monthly','Yearly'));
            ALTER TABLE members ADD COLUMN billing_basis TEXT NOT NULL DEFAULT 'Calendar' CHECK(billing_basis IN ('Calendar','Anniversary'));
            UPDATE members SET membership_start=joining_date;
            CREATE TABLE fee_policies (
                id TEXT PRIMARY KEY, effective_from TEXT NOT NULL UNIQUE, monthly_paise INTEGER NOT NULL CHECK(monthly_paise>=0),
                yearly_paise INTEGER NOT NULL CHECK(yearly_paise>=0), due_day INTEGER NOT NULL CHECK(due_day BETWEEN 1 AND 31),
                joining_mode TEXT NOT NULL CHECK(joining_mode IN ('FullPeriod','Prorated')));
            CREATE TABLE dues_assessments (
                id TEXT PRIMARY KEY, member_id TEXT NOT NULL REFERENCES members(id), policy_id TEXT NOT NULL REFERENCES fee_policies(id),
                period_start TEXT NOT NULL, period_end TEXT NOT NULL, due_date TEXT NOT NULL, amount_paise INTEGER NOT NULL CHECK(amount_paise>=0),
                calculation TEXT NOT NULL, posted_at TEXT NOT NULL, UNIQUE(member_id,period_start,period_end));
            CREATE TABLE dues_payments (
                id TEXT PRIMARY KEY, assessment_id TEXT NOT NULL REFERENCES dues_assessments(id), received_on TEXT NOT NULL,
                amount_paise INTEGER NOT NULL CHECK(amount_paise>0), reference TEXT NOT NULL, posted_at TEXT NOT NULL);
            CREATE INDEX ix_dues_payments_assessment ON dues_payments(assessment_id);
            PRAGMA user_version=2;
            """, transaction);
        command.ExecuteNonQuery(); transaction.Commit();
    }

    public IReadOnlyList<FeePolicy> GetFeePolicies() { using var db = Open(); return ReadFees(db); }
    private static List<FeePolicy> ReadFees(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, "SELECT id,effective_from,monthly_paise,yearly_paise,due_day,joining_mode FROM fee_policies ORDER BY effective_from", transaction);
        using var reader = command.ExecuteReader(); var result = new List<FeePolicy>();
        while (reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)), ReadDate(reader.GetString(1)), reader.GetInt64(2), reader.GetInt64(3), reader.GetInt32(4), Enum.Parse<JoiningChargeMode>(reader.GetString(5))));
        return result;
    }
    public void AddFeePolicy(FeePolicy policy, AuditEntry audit) => Write((db, transaction) =>
    {
        using var command = Command(db, "INSERT INTO fee_policies VALUES($id,$date,$monthly,$yearly,$due,$mode)", transaction,
            ("$id", policy.Id.ToString()), ("$date", Date(policy.EffectiveFrom)), ("$monthly", policy.MonthlyPaise), ("$yearly", policy.YearlyPaise), ("$due", policy.DueDay), ("$mode", policy.JoiningMode.ToString()));
        try { command.ExecuteNonQuery(); }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { throw new LedgerException("A fee policy already starts on that date. Choose a different effective date; existing policies are preserved."); }
        InsertAudit(db, transaction, audit);
    });

    public IReadOnlyList<DuesAssessment> GetAssessments() { using var db = Open(); return ReadAssessments(db); }
    private static List<DuesAssessment> ReadAssessments(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, "SELECT id,member_id,policy_id,period_start,period_end,due_date,amount_paise,calculation,posted_at FROM dues_assessments ORDER BY period_start,id", transaction);
        using var reader = command.ExecuteReader(); var result = new List<DuesAssessment>();
        while (reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)), Guid.Parse(reader.GetString(2)), ReadDate(reader.GetString(3)), ReadDate(reader.GetString(4)), ReadDate(reader.GetString(5)), reader.GetInt64(6), reader.GetString(7), ParseTime(reader.GetString(8))));
        return result;
    }
    public IReadOnlyList<DuesPayment> GetPayments() { using var db = Open(); return ReadPayments(db); }
    private static List<DuesPayment> ReadPayments(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var command = Command(db, "SELECT id,assessment_id,received_on,amount_paise,reference,posted_at FROM dues_payments ORDER BY received_on,id", transaction);
        using var reader = command.ExecuteReader(); var result = new List<DuesPayment>();
        while (reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)), ReadDate(reader.GetString(2)), reader.GetInt64(3), reader.GetString(4), ParseTime(reader.GetString(5))));
        return result;
    }

    public DuesAssessment PostAssessment(DuesAssessment assessment, AuditEntry audit)
    {
        var result = assessment;
        Write((db, transaction) =>
        {
            var overlap = ReadAssessments(db, transaction).FirstOrDefault(a => a.MemberId == assessment.MemberId && a.PeriodStart <= assessment.PeriodEnd && a.PeriodEnd >= assessment.PeriodStart);
            if (overlap is not null)
            {
                if (overlap.PeriodStart == assessment.PeriodStart && overlap.PeriodEnd == assessment.PeriodEnd) { result = overlap; return; }
                throw new LedgerException("An existing charge overlaps this period. Changing billing dates cannot create a second charge for the same days.");
            }
            using var command = Command(db, "INSERT INTO dues_assessments VALUES($id,$member,$policy,$start,$end,$due,$amount,$calculation,$posted)", transaction,
                ("$id", assessment.Id.ToString()), ("$member", assessment.MemberId.ToString()), ("$policy", assessment.PolicyId.ToString()), ("$start", Date(assessment.PeriodStart)),
                ("$end", Date(assessment.PeriodEnd)), ("$due", Date(assessment.DueDate)), ("$amount", assessment.AmountPaise), ("$calculation", assessment.Calculation), ("$posted", assessment.PostedAt.ToString("O")));
            command.ExecuteNonQuery(); InsertAudit(db, transaction, audit);
        });
        return result;
    }
    public DuesPayment PostPayment(DuesPayment payment, AuditEntry audit)
    {
        var result = payment;
        Write((db, transaction) =>
        {
            var payments = ReadPayments(db, transaction);
            var existing = payments.SingleOrDefault(p => p.Id == payment.Id);
            if (existing is not null)
            {
                if (existing.AssessmentId != payment.AssessmentId || existing.ReceivedOn != payment.ReceivedOn || existing.AmountPaise != payment.AmountPaise || existing.Reference != payment.Reference)
                    throw new LedgerException("This payment reference was already used for different details.");
                result = existing; return;
            }
            var assessment = ReadAssessments(db, transaction).SingleOrDefault(a => a.Id == payment.AssessmentId) ?? throw new LedgerException("Select an existing charge.");
            var remaining = assessment.AmountPaise - payments.Where(p => p.AssessmentId == payment.AssessmentId).Sum(p => p.AmountPaise);
            if (payment.AmountPaise > remaining) throw new LedgerException("The payment exceeds this charge's remaining balance.");
            using var command = Command(db, "INSERT INTO dues_payments VALUES($id,$assessment,$date,$amount,$reference,$posted)", transaction,
                ("$id", payment.Id.ToString()), ("$assessment", payment.AssessmentId.ToString()), ("$date", Date(payment.ReceivedOn)), ("$amount", payment.AmountPaise), ("$reference", payment.Reference), ("$posted", payment.PostedAt.ToString("O")));
            command.ExecuteNonQuery(); InsertAudit(db, transaction, audit);
        });
        return result;
    }
    private static void ValidateDues(SqliteConnection db)
    {
        var fees = ReadFees(db); var assessments = ReadAssessments(db); var payments = ReadPayments(db);
        if (fees.Any(f => f.MonthlyPaise < 0 || f.YearlyPaise < 0 || f.DueDay is < 1 or > 31 || !Enum.IsDefined(f.JoiningMode))) throw new LedgerException("The database contains an invalid fee policy.");
        foreach (var assessment in assessments)
        {
            if (assessment.PeriodEnd < assessment.PeriodStart || assessment.DueDate < assessment.PeriodStart || assessment.AmountPaise < 0
                || payments.Where(p => p.AssessmentId == assessment.Id).Sum(p => p.AmountPaise) > assessment.AmountPaise)
                throw new LedgerException("The database contains an inconsistent dues balance.");
        }
        if (payments.Any(p => p.AmountPaise <= 0)) throw new LedgerException("The database contains an invalid payment.");
    }
}
