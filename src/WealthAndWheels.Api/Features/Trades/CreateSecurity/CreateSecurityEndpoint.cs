using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Endpoints;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Trades.Entities;
using WealthAndWheels.Api.Features.Trades.GetSecurities;

namespace WealthAndWheels.Api.Features.Trades.CreateSecurity;

/// <summary>Adds a company or fund, and returns it so the caller can use it straight away.</summary>
public sealed class CreateSecurityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/securities", HandleAsync)
            .WithName("CreateSecurity")
            .WithValidation<CreateSecurityRequest>();

    private static async Task<Results<Ok<SecurityResponse>, ValidationProblem>> HandleAsync(
        CreateSecurityRequest request, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var isin = request.Isin?.ToUpperInvariant();

        var existing = await dbContext.Set<Security>()
            .Where(security => security.Name == name || (isin != null && security.Isin == isin))
            .Select(security => security.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["Name"] = [$"{existing} already exists."] });
        }

        var security = new Security
        {
            Name = name,
            Ticker = request.Ticker?.Trim().ToUpperInvariant(),
            Isin = isin,
            QuoteCurrency = request.QuoteCurrency,
        };
        dbContext.Add(security);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new SecurityResponse(
            security.Id, security.Name, security.Ticker, security.Isin, security.QuoteCurrency));
    }
}
