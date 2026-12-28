using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Interfaces;
using WealthAndWheels.Api.Common.Persistence;

namespace WealthAndWheels.Api.Features.Trades.ApproveSales;

/// <summary>Approves every sale of a year, or of all years. Sales with a problem are left out.</summary>
public sealed class ApproveSalesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapTradesGroup()
            .MapPost("/sales/approve-all", HandleAsync)
            .WithName("ApproveSales");

    private static async Task<Ok<ApproveSalesResponse>> HandleAsync(
        ApproveSalesRequest request, SaleApprover approver, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var (approved, problems) = await approver.ApproveAsync(
            sale => request.Year is null || sale.Date.Year == request.Year, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(new ApproveSalesResponse(approved, problems.Count, [.. problems.Distinct()]));
    }
}

public sealed record ApproveSalesRequest(int? Year = null);

public sealed record ApproveSalesResponse(int ApprovedCount, int SkippedCount, IReadOnlyList<string> Problems);
