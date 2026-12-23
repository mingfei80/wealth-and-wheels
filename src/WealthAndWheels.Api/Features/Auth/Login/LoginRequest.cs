namespace WealthAndWheels.Api.Features.Auth.Login;

public sealed record LoginRequest(string Email, string Password, bool RememberMe = false);
