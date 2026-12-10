using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed record ImportIssue(string Location, string Message);
public sealed record ExcelImportRead(ExportSnapshot? Records, IReadOnlyList<ImportIssue> Issues);
public interface ILedgerWorkbook : ILedgerExporter
{
    ExcelImportRead ReadImport(string source);
    void SaveTemplate(string destination);
    SimpleWorkbookRead ReadSimpleImport(string source);
    void SaveSimpleTemplate(string destination);
}
public sealed record ImportCount(string Records, int Added, int Skipped);
public sealed record ImportBalance(string MemberId, string Name, decimal DuesUnpaid, decimal Savings,
    decimal CalculatedLoanPrincipal, decimal PostedLoanInterest, int RegisterOnlyLoans);
public sealed record ExcelImportPreview(Guid Id, string FileName, string SourceSociety, string TargetSociety,
    IReadOnlyList<ImportCount> Counts, IReadOnlyList<ImportBalance> Balances, IReadOnlyList<ImportIssue> Issues, string CalculationSummary = "")
{
    public int Added => Counts.Sum(c => c.Added);
    public int Skipped => Counts.Sum(c => c.Skipped);
    public bool CanImport => Id != Guid.Empty && Issues.Count == 0 && Added > 0;
}
public sealed record ExcelImportReceipt(int Added, string? SafetyBackupPath);

public sealed partial class LedgerApplication
{
    private sealed record ImportPlan(Guid Session, DateTimeOffset CreatedAt, string Fingerprint, ExportSnapshot Records, int Added, string FileName);
    private readonly Dictionary<Guid, ImportPlan> importPlans = [];
    private ILedgerWorkbook Workbook => exporter as ILedgerWorkbook ?? throw new LedgerException("Excel import is not available.");

    public void SaveExcelTemplate(Guid session, string destination)
    { lock (gate) { Authorize(session, admin: true); Workbook.SaveTemplate(destination); } }

    public ExcelImportPreview PreviewExcelImport(Guid session, string source)
    {
        lock (gate)
        {
            Authorize(session, admin: true);
            foreach (var key in importPlans.Where(p => p.Value.Session == session || time.GetUtcNow() - p.Value.CreatedAt > TimeSpan.FromMinutes(30)).Select(p => p.Key).ToArray()) importPlans.Remove(key);
            var parsed = Workbook.ReadImport(source);
            return BuildExcelPreview(session, source, parsed);
        }
    }

    private ExcelImportPreview BuildExcelPreview(Guid session, string source, ExcelImportRead parsed, string calculationSummary = "")
    {
            var issues = parsed.Issues.ToList();
            var current = store.ReadExport(time.GetUtcNow());
            var counts = new List<ImportCount>();
            var balances = new List<ImportBalance>();
            var id = Guid.Empty;
            if (parsed.Records is { } incoming && issues.Count == 0)
            {
                try
                {
                    ExcelImportRules.Validate(incoming);
                    if ((incoming.Savings ?? []).Any(c => c.Account?.OpenedOn > Today || c.Transaction?.Date > Today))
                        throw new LedgerException("Savings accounts and transactions cannot be dated in the future.");
                    var candidate = ExcelImportRules.Merge(current, incoming, counts);
                    ExcelImportRules.Validate(candidate);
                    var book = new SavingsBook(candidate.Savings);
                    foreach (var member in candidate.Members.OrderBy(m => m.MemberId, StringComparer.OrdinalIgnoreCase))
                    {
                        var dues = (candidate.Assessments ?? []).Where(a => a.MemberId == member.Id).ToArray();
                        var dueIds = dues.Select(a => a.Id).ToHashSet();
                        var loans = (candidate.Loans ?? []).Where(l => l.MemberId == member.Id).ToArray();
                        var calculated = loans.Where(l => l.CalculationRulesVersion == MonthlyLoans.Policy)
                            .Select(l => new MonthlyLoans(l, (candidate.LoanEntries ?? []).Where(e => e.LoanId == l.Id)).Balances(DateOnly.MaxValue)).ToArray();
                        var account = book.Accounts.SingleOrDefault(a => a.MemberId == member.Id);
                        balances.Add(new(member.MemberId, member.FullName,
                            (dues.Sum(a => a.AmountPaise) - (candidate.Payments ?? []).Where(p => dueIds.Contains(p.AssessmentId)).Sum(p => p.AmountPaise)) / 100m,
                            account is null ? 0 : book.BalancePaise(account.Id, DateOnly.MaxValue) / 100m,
                            calculated.Sum(b => b.Principal), calculated.Sum(b => b.PostedInterest), loans.Count(l => l.CalculationRulesVersion is null)));
                    }
                    id = Guid.NewGuid();
                    importPlans[id] = new(session, time.GetUtcNow(), ExcelImportRules.Fingerprint(current), candidate, counts.Sum(c => c.Added), Path.GetFileName(source));
                }
                catch (Exception error) when (error is LedgerException or OverflowException or ArgumentException)
                { issues.Add(new("Workbook / existing ledger", error.Message)); }
            }
            return new(id, Path.GetFileName(source), parsed.Records?.SocietyName ?? "", current.SocietyName,
                counts.AsReadOnly(), balances.AsReadOnly(), issues.AsReadOnly(), calculationSummary);
    }

    public void CancelExcelImport(Guid session, Guid preview)
    { lock (gate) { Authorize(session, admin: true); if (importPlans.TryGetValue(preview, out var plan) && plan.Session == session) importPlans.Remove(preview); } }

    public ExcelImportReceipt ImportExcel(Guid session, Guid preview)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true);
            if (!importPlans.TryGetValue(preview, out var plan) || plan.Session != session)
                throw new LedgerException("Choose the workbook and review a new import preview.");
            importPlans.Remove(preview);
            if (time.GetUtcNow() - plan.CreatedAt > TimeSpan.FromMinutes(30)) throw new LedgerException("The preview expired. Review the workbook again.");
            if (plan.Added == 0) return new(0, null);
            var backup = store.ImportRecords(plan.Records, plan.Fingerprint,
                Audit(actor.Username, "Excel imported", $"{plan.FileName}: {plan.Added} new business records; existing accounts and history retained."));
            return new(plan.Added, backup);
        }
    }
}

// Shared by application preview and the transactional persistence boundary.
public static class ExcelImportRules
{
    private static string Json<T>(T value) => JsonSerializer.Serialize(value);
    public static string Fingerprint(ExportSnapshot s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Json(new
    {
        Members = s.Members.OrderBy(m => m.Id), Fees = (s.Fees ?? []).OrderBy(f => f.Id),
        Assessments = (s.Assessments ?? []).OrderBy(a => a.Id), Payments = (s.Payments ?? []).OrderBy(p => p.Id),
        Loans = (s.Loans ?? []).OrderBy(l => l.Id), Entries = (s.LoanEntries ?? []).OrderBy(e => e.Id), Savings = s.Savings ?? []
    }))));

    public static ExportSnapshot Merge(ExportSnapshot current, ExportSnapshot incoming, List<ImportCount> counts)
    {
        IReadOnlyList<T> Combine<T>(string name, IReadOnlyList<T> existing, IReadOnlyList<T> imported, Func<T, Guid> key, Func<T, string>? compare = null)
        {
            compare ??= Json;
            var found = existing.ToDictionary(key); var result = existing.ToList(); var added = 0; var skipped = 0;
            foreach (var value in imported)
            {
                if (found.TryGetValue(key(value), out var previous))
                {
                    if (compare(previous) != compare(value)) throw new LedgerException($"{name}: record {key(value)} conflicts with the existing ledger. Nothing will be overwritten.");
                    skipped++;
                }
                else { result.Add(value); found.Add(key(value), value); added++; }
            }
            counts.Add(new(name, added, skipped)); return result;
        }
        return current with
        {
            Members = Combine("Members", current.Members, incoming.Members, m => m.Id, m => Json(m with { Revision = 1 })),
            Fees = Combine("Fee policies", current.Fees ?? [], incoming.Fees ?? [], f => f.Id),
            Assessments = Combine("Dues assessments", current.Assessments ?? [], incoming.Assessments ?? [], a => a.Id),
            Payments = Combine("Dues payments", current.Payments ?? [], incoming.Payments ?? [], p => p.Id),
            Loans = Combine("Loans", current.Loans ?? [], incoming.Loans ?? [], l => l.Id),
            LoanEntries = Combine("Loan entries", current.LoanEntries ?? [], incoming.LoanEntries ?? [], e => e.Id),
            Savings = Combine("Savings records", current.Savings ?? [], incoming.Savings ?? [], c => c.Id)
        };
    }

    public static void Validate(ExportSnapshot s)
    {
        static void Unique<T>(IEnumerable<T> rows, Func<T, Guid> key, string name)
        {
            var ids = rows.Select(key).ToArray();
            if (ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length) throw new LedgerException($"{name}: blank or duplicate record ID.");
        }
        static void Text(string text, int max, string name, bool empty = false)
        { if ((!empty && string.IsNullOrWhiteSpace(text)) || text.Length > max || text.Any(char.IsControl)) throw new LedgerException($"{name}: invalid text, maximum {max} characters."); }
        Unique(s.Members, m => m.Id, "Members");
        if (s.Members.Select(m => m.MemberId.Trim().ToUpperInvariant()).Distinct().Count() != s.Members.Count)
            throw new LedgerException("Members: a Member ID already exists with a different internal ID. Keep the existing exported internal ID; members are never matched by name.");
        foreach (var m in s.Members)
        {
            Text(m.MemberId, 80, "Member ID"); Text(m.FullName, 200, "Full name");
            if (m.Revision < 1 || m.Terms.StartDate < m.JoiningDate || m.Terms.EndDate < m.Terms.StartDate || !Enum.IsDefined(m.Terms.Frequency) || !Enum.IsDefined(m.Terms.Basis))
                throw new LedgerException($"Members: invalid membership dates or terms for {m.MemberId}.");
        }
        var members = s.Members.ToDictionary(m => m.Id);
        var fees = s.Fees ?? []; var dues = s.Assessments ?? []; var payments = s.Payments ?? []; var loans = s.Loans ?? []; var entries = s.LoanEntries ?? [];
        Unique(fees, f => f.Id, "Fee policies"); Unique(dues, a => a.Id, "Dues assessments"); Unique(payments, p => p.Id, "Dues payments");
        Unique(loans, l => l.Id, "Loans"); Unique(entries, e => e.Id, "Loan entries");
        if (fees.Select(f => f.EffectiveFrom).Distinct().Count() != fees.Count) throw new LedgerException("Fee policies: duplicate effective date.");
        foreach (var f in fees)
            if (f.MonthlyPaise is < 0 or > 100_000_000_000 || f.YearlyPaise is < 0 or > 100_000_000_000 || f.DueDay is < 1 or > 31 || !Enum.IsDefined(f.JoiningMode)) throw new LedgerException("Fee policies: invalid amount, due day or joining policy.");
        var feeIds = fees.Select(f => f.Id).ToHashSet(); var dueIds = dues.Select(a => a.Id).ToHashSet();
        foreach (var a in dues)
        {
            if (!members.ContainsKey(a.MemberId) || !feeIds.Contains(a.PolicyId)) throw new LedgerException($"Dues assessments: {a.Id} refers to a missing member or fee policy.");
            if (a.PeriodEnd < a.PeriodStart || a.DueDate < a.PeriodStart || a.AmountPaise is < 0 or > 100_000_000_000 || string.IsNullOrWhiteSpace(a.Calculation))
                throw new LedgerException($"Dues assessments: invalid period, amount or calculation for {a.Id}.");
            if (payments.Where(p => p.AssessmentId == a.Id).Sum(p => p.AmountPaise) > a.AmountPaise) throw new LedgerException($"Dues payments exceed assessment {a.Id}.");
        }
        foreach (var group in dues.GroupBy(a => a.MemberId))
        {
            var ordered = group.OrderBy(a => a.PeriodStart).ToArray();
            for (var i = 1; i < ordered.Length; i++) if (ordered[i].PeriodStart <= ordered[i - 1].PeriodEnd) throw new LedgerException("Dues assessments: overlapping billing periods for a member.");
        }
        foreach (var p in payments)
        {
            if (!dueIds.Contains(p.AssessmentId) || p.AmountPaise is <= 0 or > 100_000_000_000) throw new LedgerException($"Dues payments: invalid amount or missing assessment for {p.Id}.");
            Text(p.Reference, 200, "Payment reference", empty: true);
        }
        if (loans.Select(l => l.Reference.Trim().ToUpperInvariant()).Distinct().Count() != loans.Count) throw new LedgerException("Loans: duplicate loan reference.");
        var loanIds = loans.Select(l => l.Id).ToHashSet();
        if (entries.Any(e => !loanIds.Contains(e.LoanId))) throw new LedgerException("Loan entries: a referenced loan is missing.");
        foreach (var l in loans)
        {
            l.Validate();
            if (!members.ContainsKey(l.MemberId)) throw new LedgerException($"Loans: member missing for {l.Reference}.");
            var history = entries.Where(e => e.LoanId == l.Id).OrderBy(e => e.Sequence).ToArray();
            if (history.Length > 0 && l.CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException($"Loans: {l.Reference} has entries without supported calculation rules.");
            if (l.CalculationRulesVersion == MonthlyLoans.Policy) MonthlyLoans.ValidateHistory(l, history);
        }
        var book = new SavingsBook(s.Savings);
        foreach (var a in book.Accounts)
            if (!members.TryGetValue(a.MemberId, out var member) || a.OpenedOn < member.JoiningDate) throw new LedgerException("Savings accounts: invalid member or opening date.");
    }
}
