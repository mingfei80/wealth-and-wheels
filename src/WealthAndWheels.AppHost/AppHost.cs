var builder = DistributedApplication.CreateBuilder(args);

// The "live" launch profile sets UseLiveDatabase=true. See docs/architecture.md.
var useLiveDatabase = bool.TryParse(builder.Configuration["UseLiveDatabase"], out var isLive) && isLive;

var api = builder.AddDotnetProject("api", "../WealthAndWheels.Api/WealthAndWheels.Api.csproj")
    .WithHttpHealthCheck("/health");

if (useLiveDatabase)
{
    // The separately installed live SQL Server. The connection string lives in AppHost user-secrets
    // (ConnectionStrings:wealthdb). Migrations are never applied automatically here.
    var liveDatabase = builder.AddConnectionString("wealthdb");
    api.WithReference(liveDatabase);
}
else
{
    // Development SQL Server in a container (Podman or Docker). Data survives restarts.
    var devDatabase = builder.AddSqlServer("sql")
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent)
        .AddDatabase("wealthdb");

    api.WithReference(devDatabase)
        .WaitFor(devDatabase)
        .WithEnvironment("Database__AutoMigrate", "true");
}

// The React app. Vite forwards /api to the API, so the browser sees one origin (docs/frontend.md).
builder.AddViteApp("web", "../web")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
