using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed record SimpleMember(string Location, string MemberId, string Name, DateOnly Joined, MembershipTerms Terms);
public sealed record SimpleLoan(string Location, string Reference, string MemberId, DateOnly Disbursed, long Principal,
    decimal Rate, long Emi, DateOnly FirstEmi, DateOnly? Approved, string Notes);
public sealed record SimplePayment(string Location, string LoanReference, DateOnly Date, long Amount, string Reference);
public sealed record SimpleSavings(string Location, string MemberId, DateOnly Date, long Amount, string Reference, SavingsTransactionKind Kind);
public sealed record SimpleWorkbook(IReadOnlyList<SimpleMember> Members, IReadOnlyList<SimpleLoan> Loans,
    IReadOnlyList<SimplePayment> Payments, IReadOnlyList<SimpleSavings> Savings);
public sealed record SimpleWorkbookRead(SimpleWorkbook? Records, IReadOnlyList<ImportIssue> Issues);
public sealed record SimpleApproval(string LoanReference, DateOnly? ApprovedOn);
public sealed record SimpleSavingsSetup(string MemberId, DateOnly? OpenedOn, Guid? SchemeId, DateOnly? FirstMonth);
public sealed record SimpleDayOrder(string MemberId, DateOnly Date, bool? DepositsFirst);
public sealed record SimpleImportSetup(Guid Id, string FileName, IReadOnlyList<ImportIssue> Issues,
    IReadOnlyList<SimpleApproval> Approvals, IReadOnlyList<SimpleSavingsSetup> Accounts,
    IReadOnlyList<SimpleDayOrder> SameDayOrders, IReadOnlyList<SavingsPolicy> Policies, DateOnly InterestThrough);
public sealed record SimpleImportOptions(DateOnly InterestThrough, IReadOnlyList<SimpleApproval> Approvals,
    IReadOnlyList<SimpleSavingsSetup> Accounts, IReadOnlyList<SimpleDayOrder> SameDayOrders);

public sealed partial class LedgerApplication
{
    private sealed record SimplePlan(Guid Session, DateTimeOffset Created, string Fingerprint, string FileName, SimpleWorkbook Records);
    private readonly Dictionary<Guid, SimplePlan> simplePlans = [];

    public void SaveSimpleExcelTemplate(Guid session, string destination)
    { lock (gate) { Authorize(session, admin: true); Workbook.SaveSimpleTemplate(destination); } }

    public SimpleImportSetup PrepareSimpleExcelImport(Guid session, string source)
    {
        lock (gate)
        {
            Authorize(session, admin: true);
            foreach (var key in simplePlans.Where(p => p.Value.Session == session || time.GetUtcNow() - p.Value.Created > TimeSpan.FromMinutes(30)).Select(p => p.Key).ToArray()) simplePlans.Remove(key);
            var parsed = Workbook.ReadSimpleImport(source);
            var current = store.ReadExport(time.GetUtcNow());
            var book = new SavingsBook(current.Savings);
            var id = Guid.Empty;
            var approvals = new List<SimpleApproval>(); var accounts = new List<SimpleSavingsSetup>(); var orders = new List<SimpleDayOrder>();
            if (parsed.Records is { } data && parsed.Issues.Count == 0)
            {
                approvals.AddRange(data.Loans.Where(l => l.Approved is null && !(current.Loans ?? []).Any(e => SimpleImportEngine.Key(e.Reference) == SimpleImportEngine.Key(l.Reference)))
                    .Select(l => new SimpleApproval(l.Reference, null)));
                foreach (var memberId in data.Savings.Select(s => SimpleImportEngine.Key(s.MemberId)).Distinct())
                {
                    var member = current.Members.SingleOrDefault(m => SimpleImportEngine.Key(m.MemberId) == memberId);
                    var account = book.Accounts.SingleOrDefault(a => a.MemberId == member?.Id);
                    if (account is null || !book.Enrollments.Any(e => e.AccountId == account.Id)) accounts.Add(new(memberId, account?.OpenedOn, null, null));
                }
                orders.AddRange(data.Savings.GroupBy(s => (Member: SimpleImportEngine.Key(s.MemberId), s.Date))
                    .Where(g => g.Select(s => s.Kind).Distinct().Count() > 1).Select(g => new SimpleDayOrder(g.Key.Member, g.Key.Date, null)));
                id = Guid.NewGuid(); simplePlans[id] = new(session, time.GetUtcNow(), ExcelImportRules.Fingerprint(current), Path.GetFileName(source), data);
            }
            return new(id, Path.GetFileName(source), parsed.Issues, approvals, accounts, orders, book.Policies,
                new DateOnly(Today.Year, Today.Month, 1).AddDays(-1));
        }
    }

    public void CancelSimpleExcelImport(Guid session, Guid setup)
    { lock (gate) { Authorize(session, admin: true); if (simplePlans.TryGetValue(setup, out var plan) && plan.Session == session) simplePlans.Remove(setup); } }

    public ExcelImportPreview PreviewSimpleExcelImport(Guid session, Guid setup, SimpleImportOptions options)
    {
        lock (gate)
        {
            Authorize(session, admin: true);
            foreach (var key in importPlans.Where(p => p.Value.Session == session).Select(p => p.Key).ToArray()) importPlans.Remove(key);
            if (!simplePlans.TryGetValue(setup, out var plan) || plan.Session != session || time.GetUtcNow() - plan.Created > TimeSpan.FromMinutes(30))
                throw new LedgerException("Choose the simplified workbook again. Its setup expired or belongs to another session.");
            var current = store.ReadExport(time.GetUtcNow());
            if (ExcelImportRules.Fingerprint(current) != plan.Fingerprint) throw new LedgerException("The ledger changed during import setup. Choose the workbook again.");
            ExcelImportRead parsed;
            try { parsed = new(SimpleImportEngine.Build(current, plan.Records, options, Today, time.GetUtcNow()), []); }
            catch (Exception error) when (error is LedgerException or ArgumentException or OverflowException)
            { parsed = new(null, [new("Simplified workbook / setup", error.Message)]); }
            return BuildExcelPreview(session, plan.FileName, parsed,
                $"Monthly loan interest is posted through {options.InterestThrough:yyyy-MM-dd}, after processing all receipts in date order. " +
                "Installments and interest/principal allocations use the approved monthly policy. Savings deposits fulfill contributions under the selected shared policy; withdrawals reduce balances. " +
                "Savings interest is not calculated or credited. Membership dues are not generated by this template. Review all records before closing historical months.");
        }
    }
}

internal static class SimpleImportEngine
{
    internal static string Key(string value) => value.Trim().ToUpperInvariant();
    private static Guid Id(params object[] parts) => new(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(parts))).AsSpan(0, 16));
    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static ExportSnapshot Build(ExportSnapshot current, SimpleWorkbook input, SimpleImportOptions options, DateOnly today, DateTimeOffset now)
    {
        if (options.InterestThrough > today || options.InterestThrough.Day != DateTime.DaysInMonth(options.InterestThrough.Year, options.InterestThrough.Month))
            throw new LedgerException("Interest through must be a completed calendar month-end on or before today.");
        if (input.Payments.Any(p => p.Date > today) || input.Savings.Any(s => s.Date > today) || input.Loans.Any(l => l.Disbursed > today))
            throw new LedgerException("Future loan disbursements, payments and savings transactions cannot be imported.");
        if (input.Payments.Any(p => new DateOnly(p.Date.Year, p.Date.Month, 1).AddDays(-1) > options.InterestThrough))
            throw new LedgerException("Interest through must cover all completed months before the latest loan receipt.");
        static void Unique(IEnumerable<string> keys, string label)
        { var list = keys.ToArray(); if (list.Distinct().Count() != list.Length) throw new LedgerException(label + ": duplicate identifier. Keep one row per record."); }
        Unique(input.Members.Select(m => Key(m.MemberId)), "Members"); Unique(input.Loans.Select(l => Key(l.Reference)), "Loans");
        Unique(options.Approvals.Select(a => Key(a.LoanReference)), "Approval setup"); Unique(options.Accounts.Select(a => Key(a.MemberId)), "Savings setup");
        Unique(options.SameDayOrders.Select(d => Key(d.MemberId) + "/" + Date(d.Date)), "Same-day setup");
        var members = current.Members.ToDictionary(m => Key(m.MemberId));
        foreach (var row in input.Members)
        {
            var key = Key(row.MemberId);
            members.TryGetValue(key, out var existing);
            var member = new Member(existing?.Id ?? Id("simple-member", key), existing?.MemberId ?? row.MemberId.Trim(), row.Name.Trim(), row.Joined, existing?.Revision ?? 1, row.Terms);
            if (existing is not null && member != existing) throw new LedgerException(row.Location + ": member details conflict with the existing ledger.");
            members[key] = member;
        }
        Member Member(string number, string location) => members.GetValueOrDefault(Key(number)) ?? throw new LedgerException(location + ": Member ID was not found in Members or the existing ledger.");
        var loans = (current.Loans ?? []).ToDictionary(l => Key(l.Reference));
        var entries = (current.LoanEntries ?? []).ToList();
        foreach (var row in input.Loans)
        {
            var key = Key(row.Reference); loans.TryGetValue(key, out var existing);
            var approved = row.Approved ?? existing?.ApprovedOn ?? options.Approvals.SingleOrDefault(a => Key(a.LoanReference) == key)?.ApprovedOn
                ?? throw new LedgerException(row.Location + ": enter the loan approval date in setup or the workbook.");
            var loan = new LoanRecord(existing?.Id ?? Id("simple-loan", key), Member(row.MemberId, row.Location).Id, existing?.Reference ?? row.Reference.Trim(), row.Principal,
                row.Rate, approved, row.Disbursed, LoanFrequency.Monthly, LoanFrequency.Monthly, row.FirstEmi, row.Emi, row.Notes.Trim(), MonthlyLoans.Policy, existing?.RecordedAt ?? now);
            loan.Validate();
            if (loan.DisbursedOn < today.AddYears(-100)) throw new LedgerException(row.Location + ": loans older than 100 years require a separate migration review.");
            if (existing is not null && loan != existing) throw new LedgerException(row.Location + ": loan terms conflict with the existing ledger. Import cannot change terms or enable calculations on an existing register-only loan.");
            loans[key] = loan;
        }
        foreach (var row in input.Payments) if (!loans.ContainsKey(Key(row.LoanReference))) throw new LedgerException(row.Location + ": loan reference not found.");
        var loanKeys = input.Loans.Select(l => Key(l.Reference)).Concat(input.Payments.Select(p => Key(p.LoanReference))).Distinct().ToArray();
        foreach (var key in loanKeys)
        {
            var loan = loans[key];
            if (loan.CalculationRulesVersion != MonthlyLoans.Policy) throw new LedgerException($"Loan {loan.Reference}: enable and review the monthly policy before importing receipts.");
            var history = entries.Where(e => e.LoanId == loan.Id).OrderBy(e => e.Sequence).ToList();
            var seen = new HashSet<Guid>();
            foreach (var row in input.Payments.Where(p => Key(p.LoanReference) == key).OrderBy(p => p.Date))
            {
                var id = ReceiptId("loan", loan.Id, row.Date, row.Amount, row.Reference);
                if (!seen.Add(id)) throw new LedgerException(row.Location + ": duplicate or indistinguishable payment. Give separate identical payments distinct receipt references.");
                var old = history.SingleOrDefault(e => e.Id == id);
                if (old is not null)
                {
                    if (old.Kind != LoanEntryKind.Payment || old.Date != row.Date || old.AmountPaise != row.Amount || old.Reference != row.Reference)
                        throw new LedgerException(row.Location + ": this receipt reference already has different details.");
                    continue;
                }
                if (history.Any(e => e.Kind == LoanEntryKind.Payment && (row.Reference.Length > 0 && Key(e.Reference) == Key(row.Reference) || e.Date == row.Date && e.AmountPaise == row.Amount && e.Reference == row.Reference)))
                    throw new LedgerException(row.Location + ": a matching receipt already exists with another identity. Review it instead of importing it twice.");
                try { AddCalculated(history, new MonthlyLoans(loan, history).Receive(id, row.Date, row.Amount, row.Reference)); }
                catch (LedgerException error) { throw new LedgerException(row.Location + ": " + error.Message); }
            }
            AddCalculated(history, new MonthlyLoans(loan, history).PostThrough(options.InterestThrough));
            entries.RemoveAll(e => e.LoanId == loan.Id); entries.AddRange(history);
        }
        var book = new SavingsBook(current.Savings);
        foreach (var group in input.Savings.GroupBy(s => Key(s.MemberId)).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var member = Member(group.Key, group.First().Location);
            var account = book.Accounts.SingleOrDefault(a => a.MemberId == member.Id);
            var setup = options.Accounts.SingleOrDefault(a => Key(a.MemberId) == group.Key);
            if (account is null)
            {
                var opened = setup?.OpenedOn ?? throw new LedgerException($"Member {member.MemberId}: enter the savings account opening date.");
                if (opened < member.JoiningDate || opened > today) throw new LedgerException($"Member {member.MemberId}: savings opening must be between joining date and today.");
                account = new(Id("simple-savings-account", member.Id), member.Id, opened); book.Append(new(Account: account));
            }
            else if (setup?.OpenedOn is { } opened && opened != account.OpenedOn) throw new LedgerException($"Member {member.MemberId}: the existing savings opening date cannot change.");
            var enrollment = book.Enrollments.SingleOrDefault(e => e.AccountId == account.Id);
            if (enrollment is null)
            {
                var scheme = setup?.SchemeId ?? throw new LedgerException($"Member {member.MemberId}: select a shared savings policy or explicitly choose balance only.");
                if (scheme != Guid.Empty)
                {
                    var first = setup!.FirstMonth ?? throw new LedgerException($"Member {member.MemberId}: enter the first full contribution month.");
                    book.Append(new(Enrollment: new(Id("simple-enrollment", account.Id), account.Id, scheme, first)));
                }
                else if (setup!.FirstMonth is not null) throw new LedgerException($"Member {member.MemberId}: leave the contribution month blank for balance only.");
            }
            var order = new Dictionary<DateOnly, bool>();
            foreach (var day in group.GroupBy(t => t.Date).Where(g => g.Select(t => t.Kind).Distinct().Count() > 1))
                order[day.Key] = options.SameDayOrders.SingleOrDefault(o => Key(o.MemberId) == group.Key && o.Date == day.Key)?.DepositsFirst
                    ?? throw new LedgerException($"Member {member.MemberId}, {day.Key:yyyy-MM-dd}: choose the actual order of same-day deposits and withdrawals.");
            var seen = new HashSet<Guid>();
            foreach (var row in group.OrderBy(t => t.Date).ThenBy(t => order.GetValueOrDefault(t.Date, true) ? (int)t.Kind : -(int)t.Kind))
            {
                var id = ReceiptId("savings-" + row.Kind, account.Id, row.Date, row.Amount, row.Reference);
                if (!seen.Add(id)) throw new LedgerException(row.Location + ": duplicate or indistinguishable transaction. Use distinct references for separate identical transactions.");
                var old = book.Transactions.SingleOrDefault(t => t.Id == id);
                if (old is not null)
                {
                    if (old.Date != row.Date || old.AmountPaise != row.Amount || old.Reference != row.Reference) throw new LedgerException(row.Location + ": this reference already has different details.");
                    continue;
                }
                if (book.Transactions.Any(t => t.AccountId == account.Id && t.Kind == row.Kind &&
                    (row.Reference.Length > 0 && Key(t.Reference) == Key(row.Reference) || t.Date == row.Date && t.AmountPaise == row.Amount && t.Reference == row.Reference)))
                    throw new LedgerException(row.Location + ": a matching transaction already exists with another identity. Review it instead of importing it twice.");
                try { book.Append(new(Transaction: new(id, account.Id, row.Date, row.Kind, row.Amount, row.Reference,
                    row.Kind == SavingsTransactionKind.Deposit ? book.Allocate(account.Id, row.Amount) : []))); }
                catch (LedgerException error) { throw new LedgerException(row.Location + ": " + error.Message); }
            }
        }
        return current with { Members = members.Values.ToArray(), Loans = loans.Values.ToArray(), LoanEntries = entries, Savings = book.Changes };
    }

    private static Guid ReceiptId(string type, Guid owner, DateOnly date, long amount, string reference) => reference.Length > 0
        ? Id("simple-receipt", type, owner, Key(reference)) : Id("simple-receipt", type, owner, Date(date), amount);

    private static void AddCalculated(List<LoanEntry> history, IReadOnlyList<LoanEntry> additions)
    {
        var ids = additions.ToDictionary(e => e.Id, e => e.Kind == LoanEntryKind.Payment ? e.Id : Id("simple-loan-post", e.LoanId, e.Kind.ToString(), Date(e.Date)));
        history.AddRange(additions.Select(e => e with { Id = ids[e.Id], Allocations = e.Allocations.Select(a => a with { InstallmentId = ids.GetValueOrDefault(a.InstallmentId, a.InstallmentId) }).ToArray() }));
    }
}
