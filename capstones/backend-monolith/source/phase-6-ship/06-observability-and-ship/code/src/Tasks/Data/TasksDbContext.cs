using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Tasks.Data;

internal sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "tasks". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Project>().ToTable("projects");
        model.Entity<TaskItem>().ToTable("tasks");
        model.Entity<TaskItem>().HasOne(t => t.Project).WithMany().HasForeignKey(t => t.ProjectId);
        model.Entity<Comment>().ToTable("comments");
        model.Entity<Comment>().HasOne(c => c.TaskItem).WithMany().HasForeignKey(c => c.TaskId);
        model.UseVersioned<Project>();
        model.UseVersioned<TaskItem>();
        model.Entity<TaskItem>().Property(t => t.CompletedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<Comment>().Property(c => c.CreatedAt).ValueGeneratedOnAdd();
        model.MapOutbox();
        model.MapInbox();
        model.MapIdempotency();
        model.UseSnakeCaseColumns();
    }
}
