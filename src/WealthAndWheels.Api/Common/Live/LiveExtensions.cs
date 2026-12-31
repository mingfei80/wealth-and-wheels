using Microsoft.AspNetCore.DataProtection;

namespace WealthAndWheels.Api.Common.Live;

public static class LiveExtensions
{
    /// <summary>
    /// Lets the app run as a Windows service, with its settings and keys in the folder that <c>LiveFolder</c> names. The
    /// folder is apart from the app, so a new version never replaces it (docs/live.md). Without the setting, nothing changes.
    /// </summary>
    public static WebApplicationBuilder AddLive(this WebApplicationBuilder builder)
    {
        // Only has an effect when Windows starts the app as a service. Warnings and errors then go to the Windows event log.
        builder.Services.AddWindowsService(options => options.ServiceName = "WealthAndWheels");

        if (builder.Configuration["LiveFolder"] is not { Length: > 0 } folder)
        {
            return builder;
        }

        builder.Configuration.AddJsonFile(Path.Combine(folder, "appsettings.json"), optional: false);

        // The keys of the sign-in cookies. A service has no place of its own for them, so a restart would sign everyone out.
        var keys = builder.Services.AddDataProtection()
            .SetApplicationName("WealthAndWheels")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(folder, "keys")));
        if (OperatingSystem.IsWindows())
        {
            // A copy of the keys is useless on another computer. On this one, the rights on the folder protect them.
            keys.ProtectKeysWithDpapi(protectToLocalMachine: true);
        }

        return builder;
    }
}
