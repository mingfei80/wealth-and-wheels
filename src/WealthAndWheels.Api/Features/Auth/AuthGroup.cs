namespace WealthAndWheels.Api.Features.Auth;

public static class AuthGroup
{
    public static RouteGroupBuilder MapAuthGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("/api/auth").WithTags("Auth");
}
