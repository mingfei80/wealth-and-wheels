using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace WealthAndWheels.Api.Common.Identity;

/// <summary>Household accounts to create at startup. Set in user-secrets, never in appsettings.</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public List<SeedUser> Users { get; init; } = [];
}

public sealed class SeedUser
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;
}

/// <summary>
/// Creates any configured account that doesn't exist yet. There is no public registration:
/// this is the only way accounts are created. Existing accounts are never changed.
/// </summary>
public sealed partial class UserSeeder(UserManager<AppUser> userManager, IOptions<SeedOptions> options, ILogger<UserSeeder> logger)
{
    public async Task SeedAsync()
    {
        var created = 0;
        var seedUsers = options.Value.Users;
        for (var index = 0; index < seedUsers.Count; index++)
        {
            var seedUser = seedUsers[index];
            if (await userManager.FindByEmailAsync(seedUser.Email) is not null)
            {
                continue;
            }

            var user = new AppUser
            {
                UserName = seedUser.Email,
                Email = seedUser.Email,
                EmailConfirmed = true,
                DisplayName = seedUser.DisplayName,
            };

            var result = await userManager.CreateAsync(user, seedUser.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Could not create the account in Seed:Users:{index}: {errors}");
            }

            created++;
        }

        if (created > 0)
        {
            LogUsersCreated(created);
        }
    }

    // No emails in logs: they are personal data.
    [LoggerMessage(Level = LogLevel.Information, Message = "Created {Count} seeded household account(s)")]
    private partial void LogUsersCreated(int count);
}
