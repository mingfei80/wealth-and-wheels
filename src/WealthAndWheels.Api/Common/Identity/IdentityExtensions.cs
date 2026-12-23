using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using WealthAndWheels.Api.Common.Persistence;

namespace WealthAndWheels.Api.Common.Identity;

public static class IdentityExtensions
{
    public static IHostApplicationBuilder AddIdentityAuth(this IHostApplicationBuilder builder)
    {
        builder.Services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // NIST SP 800-63B rev 4: length, not composition rules. Passphrases are welcome.
                options.Password.RequiredLength = 15;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddSignInManager()
            .AddEntityFrameworkStores<AppDbContext>();

        // OWASP: at least 210,000 PBKDF2-HMAC-SHA512 iterations (Identity defaults to 100,000).
        builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);

        builder.Services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            // __Host- prefix: browsers only accept it with Secure, Path=/ and no Domain, so it stays on this host.
            options.Cookie.Name = "__Host-wealth-and-wheels.auth";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            // Also the CSRF defence: the browser never sends this cookie on requests started by another site.
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;

            // This is an API: answer 401/403 instead of redirecting to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // Secure by default: every endpoint needs a signed-in user unless it calls AllowAnonymous().
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
        builder.Services.AddScoped<UserSeeder>();

        return builder;
    }

    /// <summary>Creates the household accounts from <c>Seed:Users</c>, if any are configured.</summary>
    public static async Task SeedUsersAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<UserSeeder>().SeedAsync();
    }
}
