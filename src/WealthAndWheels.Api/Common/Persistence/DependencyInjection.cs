using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Services;

namespace WealthAndWheels.Api.Common.Persistence;

public static class DependencyInjection
{
    /// <summary>Name of the connection string, matching the database resource in the AppHost.</summary>
    public const string ConnectionName = "wealthdb";

    public static IHostApplicationBuilder AddPersistence(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();

        // Not pooled: AppDbContext depends on the scoped ICurrentUser.
        // The default of 42 is slow when thousands of rows are saved, such as all payments after a change of the shop rules.
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString(ConnectionName), sqlServer => sqlServer.MaxBatchSize(500)));

        // Aspire adds health checks, retries, logging and tracing.
        builder.EnrichSqlServerDbContext<AppDbContext>();

        return builder;
    }

    /// <summary>
    /// Applies pending migrations only when <c>Database:AutoMigrate</c> is true.
    /// The AppHost sets it for the development container only, never for the live database.
    /// </summary>
    public static async Task MigrateDatabaseIfEnabledAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Database:AutoMigrate"))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
