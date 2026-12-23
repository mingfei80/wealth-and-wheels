var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var app = builder.Build();

// /health and /alive (Development only; see ServiceDefaults).
app.MapDefaultEndpoints();

app.Run();
