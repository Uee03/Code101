using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Notifications.Data;

internal sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "notifications". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Notification>().ToTable("notifications");
        model.Entity<Notification>().Property(n => n.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<AuditEntry>().ToTable("audit_log").Property(a => a.Details).HasColumnType("jsonb");
        model.MapInbox();
        model.UseSnakeCaseColumns();
    }
}
