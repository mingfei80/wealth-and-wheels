var builder = DistributedApplication.CreateBuilder(args);

// Development only. Live is a Windows service, without Aspire (docs/live.md).
// The SQL Server runs in a container (Podman or Docker). Data survives restarts.
var database = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("wealthdb");

var api = builder.AddDotnetProject("api", "../WealthAndWheels.Api/WealthAndWheels.Api.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Database__AutoMigrate", "true");

// The React app. Vite forwards /api to the API, so the browser sees one origin (docs/frontend.md).
builder.AddViteApp("web", "../web")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
