using System.Text.Json;
using CooperativeLedger.Domain;

namespace CooperativeLedger.Application;

public sealed partial class LedgerApplication(ILedgerStore store, ILedgerExporter exporter, TimeProvider? clock = null)
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, Guid> sessions = [];
    private readonly TimeProvider time = clock ?? TimeProvider.System;

    public bool IsInitialized { get { lock (gate) return store.IsInitialized; } }
    public string SocietyName { get { lock (gate) return store.SocietyName; } }

    public void Setup(string societyName, string username, string password)
    {
        lock (gate)
        {
            if (store.IsInitialized) throw new LedgerException("This ledger already has an administrator. Sign in to continue.");
            societyName = Required(societyName, "Society name", 200);
            username = Required(username, "Username", 80);
            ValidatePassword(password);
            var account = new StaffAccount(Guid.NewGuid(), username, StaffRole.Administrator);
            store.Setup(societyName, new(account, PasswordHash.Create(password)), Audit(username, "Setup", societyName));
        }
    }

    public Guid SignIn(string username, string password)
    {
        lock (gate)
        {
            var account = store.FindAccount(username.Trim());
            if (account is null || !PasswordHash.Verify(password, account.PasswordHash))
                throw new LedgerException("The username or password is incorrect.");
            var token = Guid.NewGuid();
            sessions.Add(token, account.Account.Id);
            return token;
        }
    }

    public void SignOut(Guid session)
    {
        lock (gate)
        {
            sessions.Remove(session);
            foreach (var key in importPlans.Where(p => p.Value.Session == session).Select(p => p.Key).ToArray()) importPlans.Remove(key);
            foreach (var key in simplePlans.Where(p => p.Value.Session == session).Select(p => p.Key).ToArray()) simplePlans.Remove(key);
        }
    }
    public StaffAccount CurrentAccount(Guid session) { lock (gate) return Authorize(session); }
    public BackupReceipt? LastBackup(Guid session) { lock (gate) { Authorize(session); return store.LastBackup; } }

    public IReadOnlyList<Member> SearchMembers(Guid session, string search = "")
    {
        lock (gate)
        {
            Authorize(session);
            search = search.Trim();
            return store.GetMembers().Where(m => m.MemberId.Contains(search, StringComparison.OrdinalIgnoreCase)
                || m.FullName.Contains(search, StringComparison.OrdinalIgnoreCase))
                .OrderBy(m => m.FullName, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.MemberId, StringComparer.Ordinal).ToArray();
        }
    }

    public Member SaveMember(Guid session, Guid? id, string memberId, string fullName, DateOnly joiningDate, int revision = 0, MembershipTerms? membership = null)
    {
        lock (gate)
        {
            var actor = Authorize(session);
            memberId = Required(memberId, "Member ID", 80);
            fullName = Required(fullName, "Full name", 200);
            var previous = id is null ? null : store.GetMembers().SingleOrDefault(m => m.Id == id);
            if (id is not null && previous is null) throw new LedgerException("This member no longer exists. Refresh the register.");
            if (id is {} existingId && store.GetSavings().Accounts.Any(a => a.MemberId == existingId && a.OpenedOn < joiningDate))
                throw new LedgerException("Joining date cannot be after this member's savings account opening date.");
            var proposed = new Member(id ?? Guid.NewGuid(), memberId, fullName, joiningDate, revision,
                membership ?? previous?.Terms ?? new(joiningDate, null, MembershipFrequency.Yearly, BillingBasis.Calendar));
            ValidateMembership(proposed.Terms, joiningDate);
            return store.SaveMember(proposed, Audit(actor.Username, id is null ? "Member created" : "Member edited",
                JsonSerializer.Serialize(new { Before = previous, After = proposed with { Revision = revision + 1 } })));
        }
    }

    public IReadOnlyList<StaffAccount> GetStaff(Guid session)
    {
        lock (gate) { Authorize(session, admin: true); return store.GetStaff(); }
    }

    public void CreateStaff(Guid session, string username, string password)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true);
            username = Required(username, "Username", 80);
            ValidatePassword(password);
            store.AddStaff(new(new(Guid.NewGuid(), username, StaffRole.Staff), PasswordHash.Create(password)),
                Audit(actor.Username, "Staff created", username));
        }
    }

    public void ResetStaffPassword(Guid session, Guid accountId, string password)
    {
        lock (gate)
        {
            var actor = Authorize(session, admin: true);
            var target = store.GetAccount(accountId) ?? throw new LedgerException("Select an existing staff account.");
            if (target.Account.Role != StaffRole.Staff) throw new LedgerException("Use Change my password for the administrator account.");
            ValidatePassword(password);
            store.SetPassword(accountId, PasswordHash.Create(password), Audit(actor.Username, "Staff password reset", target.Account.Username));
            RevokeSessions(accountId);
        }
    }

    public void ChangePassword(Guid session, string currentPassword, string newPassword)
    {
        lock (gate)
        {
            var actor = Authorize(session);
            if (!PasswordHash.Verify(currentPassword, store.GetAccount(actor.Id)!.PasswordHash))
                throw new LedgerException("The current password is incorrect.");
            ValidatePassword(newPassword);
            store.SetPassword(actor.Id, PasswordHash.Create(newPassword), Audit(actor.Username, "Password changed", actor.Username));
            RevokeSessions(actor.Id);
        }
    }

    public BackupReceipt Backup(Guid session, string destination)
    {
        lock (gate) { Authorize(session); return store.Backup(destination, time.GetUtcNow()); }
    }

    public RestoreReceipt Restore(Guid session, string source)
    {
        lock (gate)
        {
            Authorize(session, admin: true);
            var receipt = store.Restore(source);
            sessions.Clear();
            importPlans.Clear();
            simplePlans.Clear();
            return receipt;
        }
    }

    public void ExportExcel(Guid session, string destination)
    {
        lock (gate) { Authorize(session); exporter.Export(store.ReadExport(time.GetUtcNow()), destination); }
    }

    private StaffAccount Authorize(Guid session, bool admin = false)
    {
        if (!sessions.TryGetValue(session, out var id) || store.GetAccount(id) is not { } stored)
            throw new LedgerException("Please sign in again.");
        if (admin && stored.Account.Role != StaffRole.Administrator) throw new LedgerException("An administrator must perform this action.");
        return stored.Account;
    }

    private void RevokeSessions(Guid accountId)
    {
        foreach (var key in sessions.Where(s => s.Value == accountId).Select(s => s.Key).ToArray()) sessions.Remove(key);
    }

    private AuditEntry Audit(string actor, string action, string detail) => new(Guid.NewGuid(), time.GetUtcNow(), actor, action, detail);
    private static string Required(string value, string field, int max)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Length > max) throw new LedgerException($"{field} must contain 1 to {max} characters.");
        if (value.Any(char.IsControl)) throw new LedgerException($"{field} cannot contain control characters.");
        return value;
    }
    private static void ValidatePassword(string password)
    {
        if (password.Length < 8 || password.Length > 256) throw new LedgerException("Use a password with 8 to 256 characters.");
    }
}
