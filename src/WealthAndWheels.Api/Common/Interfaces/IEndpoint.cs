namespace WealthAndWheels.Api.Common.Interfaces;

/// <summary>
/// One HTTP endpoint (one use case). Implementations are discovered at startup;
/// see <c>EndpointExtensions</c>.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
