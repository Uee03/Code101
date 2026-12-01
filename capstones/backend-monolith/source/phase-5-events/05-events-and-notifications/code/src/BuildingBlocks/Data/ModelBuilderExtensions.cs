using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace TasksTeams.BuildingBlocks.Data;

public static partial class ModelBuilderExtensions
{
    // Columns the database fills in (defaults and triggers). EF Core leaves them out of INSERT and UPDATE and reads the result back.
    // Version is also the concurrency token: UPDATE ... WHERE version = <the version the client saw>.
    public static ModelBuilder UseVersioned<TEntity>(this ModelBuilder model) where TEntity : class
    {
        var entity = model.Entity<TEntity>();
        entity.Property<int>("Version").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
        entity.Property<DateTimeOffset>("CreatedAt").ValueGeneratedOnAdd();
        entity.Property<DateTimeOffset>("UpdatedAt").ValueGeneratedOnAddOrUpdate();
        return model;
    }

    // The tables use snake_case column names. Call this last, after every entity of the model is configured.
    public static ModelBuilder UseSnakeCaseColumns(this ModelBuilder model)
    {
        foreach (var property in model.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            property.SetColumnName(SnakeCase().Replace(property.Name, "$1_$2").ToLowerInvariant());
        }
        return model;
    }

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex SnakeCase();
}
