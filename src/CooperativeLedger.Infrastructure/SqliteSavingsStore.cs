using System.Text.Json;
using CooperativeLedger.Domain;
using Microsoft.Data.Sqlite;

namespace CooperativeLedger.Infrastructure;

public sealed partial class SqliteLedgerStore
{
    private static void UpgradeSavings(SqliteConnection db)
    {
        if (Convert.ToInt64(Scalar(db, "PRAGMA user_version")) != 4) return;
        using var transaction = db.BeginTransaction();
        using var command = Command(db, """
            CREATE TABLE IF NOT EXISTS savings_entries (
                sequence INTEGER PRIMARY KEY, id TEXT NOT NULL UNIQUE, payload TEXT NOT NULL);
            PRAGMA user_version=5;
            """, transaction);
        command.ExecuteNonQuery(); transaction.Commit();
    }

    public SavingsBook GetSavings() { using var db = Open(); return ReadSavings(db); }
    private static SavingsBook ReadSavings(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        try
        {
            var book = new SavingsBook();
            using var command = Command(db, "SELECT sequence,id,payload FROM savings_entries ORDER BY sequence", transaction);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var change = JsonSerializer.Deserialize<SavingsChange>(reader.GetString(2)) ?? throw new LedgerException("Invalid savings record.");
                if (reader.GetInt64(0) != book.Changes.Count + 1 || Guid.Parse(reader.GetString(1)) != change.Id)
                    throw new LedgerException("The savings history has an invalid sequence or identifier.");
                book.Append(change);
            }
            return book;
        }
        catch (JsonException) { throw new LedgerException("The savings history contains damaged data."); }
    }

    private static void ValidateSavingsMembers(SavingsBook book, IReadOnlyList<Member> members)
    {
        foreach (var account in book.Accounts)
        {
            var member = members.SingleOrDefault(m => m.Id == account.MemberId);
            if (member is null || member.JoiningDate > account.OpenedOn) throw new LedgerException("A savings account has an invalid member or opening date.");
        }
    }

    public void AppendSavings(SavingsChange change, int expectedCount, AuditEntry audit) => Write((db, transaction) =>
    {
        var book = ReadSavings(db, transaction);
        if (book.Changes.Count != expectedCount) throw new LedgerException("Savings changed since this action started. Refresh and try again.");
        book.Append(change); ValidateSavingsMembers(book, ReadMembers(db, transaction));
        using var command = Command(db, "INSERT INTO savings_entries VALUES($sequence,$id,$payload)", transaction,
            ("$sequence", expectedCount + 1), ("$id", change.Id.ToString()), ("$payload", JsonSerializer.Serialize(change)));
        command.ExecuteNonQuery(); InsertAudit(db, transaction, audit);
    });
}
