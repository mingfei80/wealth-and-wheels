using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using WealthAndWheels.Api.Common.Identity;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Features.Auth.Login;

/// <summary>Signs in with email and password, and sets the auth cookie.</summary>
public sealed class LoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapAuthGroup()
            .MapPost("/login", HandleAsync)
            .AllowAnonymous() // Must be public: this is how users sign in.
            .WithName("Login")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> HandleAsync(
        LoginRequest request, SignInManager<AppUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["Email and password are required."],
            });
        }

        // Each failure counts towards lockout (5 attempts, then 15 minutes).
        var result = await signInManager.PasswordSignInAsync(
            request.Email, request.Password, request.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return TypedResults.NoContent();
        }

        // One message for every failure, so a caller can't tell which accounts exist.
        return TypedResults.Problem(
            title: "Sign-in failed",
            detail: "Email or password is incorrect, or the account is temporarily locked.",
            statusCode: StatusCodes.Status401Unauthorized);
    }
}
