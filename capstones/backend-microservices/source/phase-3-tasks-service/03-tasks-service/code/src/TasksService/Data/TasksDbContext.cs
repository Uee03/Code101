using Code101.Kit;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Data;

public sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : ServiceDbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<TeamRef> TeamRefs => Set<TeamRef>();
    public DbSet<MemberRef> MemberRefs => Set<MemberRef>();
    public DbSet<UserRef> UserRefs => Set<UserRef>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<Project>().ToTable("projects");
        model.Entity<TaskItem>().ToTable("tasks");
        model.Entity<Comment>().ToTable("comments");
        model.Entity<TeamRef>().ToTable("team_refs").HasKey(t => t.TeamId);
        model.Entity<MemberRef>().ToTable("member_refs").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<UserRef>().ToTable("user_refs");

        // The relationship exists in the model only (there is no foreign key in the database): it lets a comment be projected with its author.
        model.Entity<Comment>().HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId);

        // Columns the database fills in (defaults and triggers). Version is also the concurrency token.
        foreach (var versioned in new[] { typeof(Project), typeof(TaskItem) })
        {
            model.Entity(versioned).Property(nameof(Project.Version)).IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
            model.Entity(versioned).Property(nameof(Project.CreatedAt)).ValueGeneratedOnAdd();
            model.Entity(versioned).Property(nameof(Project.UpdatedAt)).ValueGeneratedOnAddOrUpdate();
        }
        model.Entity<TaskItem>().Property(t => t.CompletedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<Comment>().Property(c => c.CreatedAt).ValueGeneratedOnAdd();

        model.UseSnakeCaseColumns();
    }
}
