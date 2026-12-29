namespace WealthAndWheels.Api.Features.Trades.Prices;

/// <summary>Answers 502 when the price provider doesn't, so the web app can say that and keep showing the saved prices.</summary>
public sealed class PriceProviderFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (PriceProviderException exception)
        {
            return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
