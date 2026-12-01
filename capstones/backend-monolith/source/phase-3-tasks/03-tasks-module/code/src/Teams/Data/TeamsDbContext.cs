using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Teams.Data;

internal sealed class TeamsDbContext(DbContextOptions<TeamsDbContext> options) : DbContext(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> Members => Set<TeamMember>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "teams". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Team>().ToTable("teams");
        model.Entity<Team>().HasMany(t => t.Members).WithOne(m => m.Team).HasForeignKey(m => m.TeamId);
        model.Entity<TeamMember>().ToTable("team_members").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<TeamMember>().Property(m => m.JoinedAt).ValueGeneratedOnAdd();
        model.UseVersioned<Team>();
        model.MapOutbox();
        model.MapIdempotency();
        model.UseSnakeCaseColumns();
    }
}
