namespace WealthAndWheels.Api.Features.Trades;

public static class TradesGroup
{
    /// <summary>Schema of every table in this module.</summary>
    public const string Schema = "trades";

    public static RouteGroupBuilder MapTradesGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("/api/trades").WithTags("Trades");
}
