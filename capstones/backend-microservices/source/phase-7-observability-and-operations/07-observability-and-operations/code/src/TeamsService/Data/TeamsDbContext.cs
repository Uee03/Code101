using Code101.Kit;
using Code101.TeamsService.Sagas;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Data;

public sealed class TeamsDbContext(DbContextOptions<TeamsDbContext> options) : ServiceDbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamDeletionSaga> Sagas => Set<TeamDeletionSaga>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<User>().ToTable("users");
        model.Entity<Team>().ToTable("teams");
        model.Entity<TeamMember>().ToTable("team_members").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<TeamDeletionSaga>().ToTable("team_deletion_sagas");

        // Columns the database fills in (defaults and triggers). EF Core leaves them out of INSERT and UPDATE and reads the result back.
        // Version is also the concurrency token: UPDATE ... WHERE version = <the version the client saw>.
        model.Entity<Team>().Property(t => t.Version).IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
        model.Entity<Team>().Property(t => t.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<Team>().Property(t => t.UpdatedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<TeamMember>().Property(m => m.JoinedAt).ValueGeneratedOnAdd();

        model.UseSnakeCaseColumns();
    }
}
