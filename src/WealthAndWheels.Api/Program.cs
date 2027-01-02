using FluentValidation;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Identity;
using WealthAndWheels.Api.Common.Live;
using WealthAndWheels.Api.Common.OpenApi;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Common.WebPages;
using WealthAndWheels.Api.Features.Expenses.Importing;
using WealthAndWheels.Api.Features.Expenses.Sorting;
using WealthAndWheels.Api.Features.Trades.ApproveSales;
using WealthAndWheels.Api.Features.Trades.GetSaleYears;
using WealthAndWheels.Api.Features.Trades.GetCurrent;
using WealthAndWheels.Api.Features.Trades.Holdings;
using WealthAndWheels.Api.Features.Trades.Importing;
using WealthAndWheels.Api.Features.Trades.Prices;
using WealthAndWheels.Api.Features.Trades.SuggestTickers;

var builder = WebApplication.CreateBuilder(args);

builder.AddLive();
builder.AddServiceDefaults();
builder.AddPersistence();
builder.AddIdentityAuth();
builder.Services.AddProblemDetails();
builder.Services.AddApiDescription();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddSingleton<IBrokerFileReader, T1FileReader>();
builder.Services.AddSingleton<IBrokerFileReader, T2FileReader>();
builder.Services.AddSingleton<IBrokerFileReader, T3FileReader>();
builder.Services.AddScoped<ImportPlanner>();
builder.Services.AddScoped<CompanyMatcher>();
builder.Services.AddScoped<HoldingReader>();
builder.Services.AddScoped<SaleReader>();
builder.Services.AddScoped<SaleApprover>();
builder.Services.AddScoped<SaleYearReader>();
builder.Services.AddScoped<PriceUpdater>();
builder.Services.AddScoped<PriceReader>();
builder.Services.AddScoped<CurrentReader>();
builder.Services.AddScoped<TradeEstimator>();
builder.Services.AddSingleton<IStatementFileReader, E1FileReader>();
builder.Services.AddSingleton<IStatementFileReader, E2FileReader>();
builder.Services.AddSingleton<IStatementFileReader, E3FileReader>();
builder.Services.AddSingleton<IStatementFileReader, E4FileReader>();
builder.Services.AddSingleton<IStatementFileReader, E5FileReader>();
builder.Services.AddScoped<StatementPlanner>();
builder.Services.AddScoped<PaymentSorter>();
builder.Services.AddScoped<ShopRuleFilePlanner>();
builder.Services.AddTransient<TickerFinder>();
builder.Services.AddHttpClient<IPriceProvider, YahooPriceProvider>(client =>
{
    client.BaseAddress = YahooPriceProvider.BaseAddress;
    // Yahoo refuses a request without one.
    client.DefaultRequestHeaders.UserAgent.ParseAdd("price-client/1.0");
});
builder.Services.AddEndpoints(typeof(Program).Assembly);

var app = builder.Build();

if (!OpenApiExtensions.IsDescribingApi)
{
    await app.MigrateDatabaseIfEnabledAsync();
    await app.SeedUsersAsync();
}

if (!app.Environment.IsDevelopment())
{
    // ProblemDetails without stack traces, and HTTPS only. Development shows the detailed error page instead.
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
    app.UseWebPageFiles();
}

app.UseAuthentication();
app.UseAuthorization();

// /health and /alive (Development only; see ServiceDefaults).
app.MapDefaultEndpoints();
app.MapEndpoints();

if (!app.Environment.IsDevelopment())
{
    app.MapWebPages();
}

await app.RunAsync();

/// <summary>Entry point. Public so integration tests can host the app with WebApplicationFactory.</summary>
public partial class Program;
