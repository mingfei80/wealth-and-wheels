using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using WealthAndWheels.Api.Common.Identity;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Auth.Logout;

/// <summary>Signs out and clears the auth cookie.</summary>
public sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapAuthGroup()
            .MapPost("/logout", HandleAsync)
            .WithName("Logout");

    private static async Task<NoContent> HandleAsync(SignInManager<AppUser> signInManager)
    {
        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }
}
