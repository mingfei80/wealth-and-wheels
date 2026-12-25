using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using WealthAndWheels.Api.Common.Identity;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Auth.GetCurrentUser;

/// <summary>Returns the signed-in user. The web app calls it on load to know whether to show the login page.</summary>
public sealed class GetCurrentUserEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapAuthGroup()
            .MapGet("/me", HandleAsync)
            .WithName("GetCurrentUser")
            .Produces(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<GetCurrentUserResponse>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal, UserManager<AppUser> userManager)
    {
        // The cookie can outlive the account (for example, if it was deleted).
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new GetCurrentUserResponse(user.Id, user.Email ?? string.Empty, user.DisplayName));
    }
}
