using Microsoft.Net.Http.Headers;

namespace WealthAndWheels.Api.Common.WebPages;

/// <summary>
/// Serves the built web app from the same address as the API, so the strict auth cookie works. "dotnet publish" puts it
/// in wwwroot. In development, Vite serves the web app instead.
/// </summary>
public static class WebPagesExtensions
{
    private static readonly StaticFileOptions _options = new()
    {
        OnPrepareResponse = context =>
        {
            // Vite puts a hash in the names of the assets, so they never change. The page that names them does, after a deploy.
            context.Context.Response.Headers[HeaderNames.CacheControl] =
                context.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache";
        },
    };

    /// <summary>Call this before the authorization: the sign-in page needs its scripts before anyone is signed in.</summary>
    public static WebApplication UseWebPageFiles(this WebApplication app)
    {
        app.UseStaticFiles(_options);
        return app;
    }

    /// <summary>Every other address opens the web app, which shows the right page itself.</summary>
    public static WebApplication MapWebPages(this WebApplication app)
    {
        // Public: the page has no data, and it shows the sign-in form.
        app.MapFallbackToFile("index.html", _options).AllowAnonymous();

        // An unknown API address is an error, not a page.
        app.MapFallback("/api/{**path}", () => TypedResults.NotFound()).ExcludeFromDescription();
        return app;
    }
}
