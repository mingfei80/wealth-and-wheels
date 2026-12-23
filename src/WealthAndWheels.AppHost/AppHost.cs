var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../WealthAndWheels.Api/WealthAndWheels.Api.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
