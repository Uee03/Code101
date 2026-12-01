using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Code101.Kit;

public static class DbTransactions
{
    // Starts a transaction and tells the audit trigger who is acting; the setting lasts until the transaction ends.
    public static async Task<IDbContextTransaction> BeginWriteAsync(this ServiceDbContext db, Guid actorId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {actorId.ToString()}, true)", ct);
        return transaction;
    }

    // Runs the work inside one transaction. Changes that are still pending (an outbox row added by Emit, for example) are saved before the commit.
    public static async Task<T> WriteAsync<T>(this ServiceDbContext db, Guid actorId, Func<Task<T>> work, CancellationToken ct)
    {
        await using var transaction = await db.BeginWriteAsync(actorId, ct);
        var result = await work();
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return result;
    }

    // Records an event in the outbox table. It is saved by the same SaveChanges and the same transaction as the business change,
    // so the change and its event exist together or not at all. The current trace and correlation id travel with it.
    public static void Emit(this ServiceDbContext db, string type, object payload) =>
        db.Outbox.Add(new OutboxMessage
        {
            MessageId = Guid.NewGuid(),
            Type = type,
            Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
            TraceParent = Activity.Current?.Id,
            CorrelationId = CorrelationContext.Current,
        });
}
