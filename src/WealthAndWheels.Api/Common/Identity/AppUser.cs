using Microsoft.AspNetCore.Identity;

namespace WealthAndWheels.Api.Common.Identity;

/// <summary>A household member who can sign in.</summary>
public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}
