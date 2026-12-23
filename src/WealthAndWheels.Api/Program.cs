using WealthAndWheels.Api.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();

var app = builder.Build();

await app.MigrateDatabaseIfEnabledAsync();

// /health and /alive (Development only; see ServiceDefaults).
app.MapDefaultEndpoints();

await app.RunAsync();
