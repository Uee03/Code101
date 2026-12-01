using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.BuildingBlocks.Data;

// A row of the module's idempotency_keys table (see V001_init.sql). The module never edits it by hand: Idempotency does.
public sealed class IdempotencyRecord
{
    public Guid UserId { get; set; }
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int? StatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

// Idempotency-Key support for the create operations. The key row is written inside the same transaction as the new
// resource, so either both exist or neither does. A second request with the same key waits on the first one's row,
// then finds the stored response and replays it. Every module that has create operations owns its own idempotency_keys table.
public static class Idempotency
{
    public static ModelBuilder MapIdempotency(this ModelBuilder model)
    {
        var keys = model.Entity<IdempotencyRecord>();
        keys.ToTable("idempotency_keys").HasKey(k => new { k.UserId, k.Key });
        keys.Property(k => k.ResponseBody).HasColumnType("jsonb");
        keys.Property(k => k.CreatedAt).ValueGeneratedOnAdd();
        keys.Property(k => k.ExpiresAt).ValueGeneratedOnAdd();
        return model;
    }

    public static async Task<(T Value, bool Replayed)> RunAsync<T>(DbContext db, Guid userId, HttpContext http, string? key,
        object request, Func<Task<T>> create, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (key is null)
        {
            var value = await create();
            await transaction.CommitAsync(ct);
            return (value, false);
        }
        // The schema name comes from the model (our own code), never from the request, so it is safe to put in the SQL text.
        var schema = db.Model.GetDefaultSchema() ?? throw new InvalidOperationException("The DbContext has no default schema.");
        var hash = Hash(http, request);
        var stored = await ReserveAsync(db, schema, userId, key, hash, ct);
        if (stored is not null)
        {
            return (JsonSerializer.Deserialize<T>(stored, JsonSerializerOptions.Web)!, true);
        }
        var created = await create();
        var body = JsonSerializer.Serialize(created, JsonSerializerOptions.Web);
        await db.Database.ExecuteSqlRawAsync(
            $"UPDATE {schema}.idempotency_keys SET status_code = 201, response_body = @body::jsonb WHERE user_id = @u AND key = @k",
            [new NpgsqlParameter("body", body), new NpgsqlParameter("u", userId), new NpgsqlParameter("k", key)], ct);
        await transaction.CommitAsync(ct);
        return (created, false);
    }

    // Returns the stored response body for a replay, or null when this request is the first one with the key.
    private static async Task<string?> ReserveAsync(DbContext db, string schema, Guid userId, string key, string hash,
        CancellationToken ct)
    {
        if (key.Length is < 8 or > 128)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key must be 8 to 128 characters long.");
        }
        // A key whose 24 hours are over counts as new: the upsert resets it.
        var reserved = await db.Database.ExecuteSqlRawAsync(
            $"""
             INSERT INTO {schema}.idempotency_keys (user_id, key, request_hash) VALUES (@u, @k, @h)
             ON CONFLICT (user_id, key) DO UPDATE
                SET request_hash = EXCLUDED.request_hash, status_code = NULL, response_body = NULL,
                    created_at = now(), expires_at = now() + interval '24 hours'
              WHERE {schema}.idempotency_keys.expires_at < now()
             """,
            [new NpgsqlParameter("u", userId), new NpgsqlParameter("k", key), new NpgsqlParameter("h", hash)], ct);
        if (reserved == 1)
        {
            return null;
        }
        var row = await db.Set<IdempotencyRecord>().AsNoTracking().SingleAsync(k => k.UserId == userId && k.Key == key, ct);
        if (row.RequestHash != hash)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key was already used with a different request.");
        }
        return row.ResponseBody ?? throw ProblemException.Conflict("A request with this Idempotency-Key is still being processed.");
    }

    private static string Hash(HttpContext http, object request)
    {
        var text = $"{http.Request.Method} {http.Request.Path}\n{JsonSerializer.Serialize(request, request.GetType(), JsonSerializerOptions.Web)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
