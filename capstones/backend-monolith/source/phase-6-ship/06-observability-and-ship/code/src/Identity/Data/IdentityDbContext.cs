using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;

namespace TasksTeams.Identity.Data;

internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "identity". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<User>().ToTable("users");
        model.Entity<User>().Property(u => u.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<User>().Property(u => u.UpdatedAt).ValueGeneratedOnAddOrUpdate();
        model.UseSnakeCaseColumns();
    }
}
