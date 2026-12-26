using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using WealthAndWheels.Api.Common.Persistence;

namespace WealthAndWheels.Api.IntegrationTests.Persistence;

/// <summary>Checks the database rules in docs/conventions.md for every module table.</summary>
public sealed class DatabaseNamingTests
{
    private static readonly string[] _booleanPrefixes = ["Is", "Has", "Needs"];

    [Fact]
    public void ModuleTables_FollowTheNamingRules()
    {
        using var dbContext = new DesignTimeDbContextFactory().CreateDbContext([]);
        var entities = dbContext.Model.GetEntityTypes()
            .Where(entity => entity.ClrType.Namespace!.Contains(".Features.", StringComparison.Ordinal))
            .ToList();

        entities.ShouldNotBeEmpty();
        entities.SelectMany(FindProblems).ShouldBeEmpty();
    }

    private static IEnumerable<string> FindProblems(IEntityType entity)
    {
        var name = entity.ClrType.Name;

        // Features.Trades.Entities -> "trades"
        var module = entity.ClrType.Namespace!.Split(".Features.")[1].Split('.')[0].ToLowerInvariant();
        if (entity.GetSchema() != module)
        {
            yield return $"{name}: schema should be '{module}'.";
        }

        if (entity.GetTableName() is not { } table || table == name || !table.EndsWith('s'))
        {
            yield return $"{name}: the table name should be plural.";
        }

        if (entity.FindPrimaryKey()?.Properties is not [{ Name: "Id" }])
        {
            yield return $"{name}: the primary key should be Id.";
        }

        foreach (var property in entity.GetProperties())
        {
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            var isValid = type switch
            {
                _ when type == typeof(DateOnly) => property.Name.EndsWith("Date", StringComparison.Ordinal),
                _ when type == typeof(DateTimeOffset) => property.Name.EndsWith("At", StringComparison.Ordinal),
                _ when type == typeof(bool) => _booleanPrefixes.Any(prefix => property.Name.StartsWith(prefix, StringComparison.Ordinal)),
                _ => type != typeof(DateTime),
            };

            if (!isValid)
            {
                yield return $"{name}.{property.Name}: the name or type breaks the column rules.";
            }
        }
    }
}
