using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

// The base of every service's DbContext: the tables all four databases share (outbox, inbox, idempotency keys, audit log).
public abstract class ServiceDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<OutboxMessage>().ToTable("outbox_messages").Property(m => m.Payload).HasColumnType("jsonb");
        model.Entity<OutboxMessage>().Property(m => m.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<InboxMessage>().ToTable("inbox_messages").HasKey(m => new { m.Consumer, m.MessageId });
        model.Entity<InboxMessage>().Property(m => m.ReceivedAt).ValueGeneratedOnAdd();
        model.Entity<IdempotencyKey>().ToTable("idempotency_keys").HasKey(k => new { k.UserId, k.Key });
        model.Entity<IdempotencyKey>().Property(k => k.ResponseBody).HasColumnType("jsonb");
        model.Entity<AuditEntry>().ToTable("audit_log").Property(a => a.Details).HasColumnType("jsonb");
    }
}

public static class ModelBuilderExtensions
{
    private static readonly Regex SnakeCase = new("([a-z0-9])([A-Z])", RegexOptions.Compiled);

    // The tables use snake_case column names. Call this last in OnModelCreating, after every entity is configured.
    public static void UseSnakeCaseColumns(this ModelBuilder model)
    {
        foreach (var property in model.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(SnakeCase.Replace(property.Name, "$1_$2").ToLowerInvariant());
        }
    }
}
