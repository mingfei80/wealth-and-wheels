using System.Reflection;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Common.Endpoints;

public static class EndpointExtensions
{
    /// <summary>Registers every concrete <see cref="IEndpoint"/> in the assembly.</summary>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        var endpointTypes = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && type.IsAssignableTo(typeof(IEndpoint)))
            // The assembly order depends on the system that built it. The API description must not.
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var endpointType in endpointTypes)
        {
            services.AddTransient(typeof(IEndpoint), endpointType);
        }

        return services;
    }

    /// <summary>Maps every registered <see cref="IEndpoint"/>.</summary>
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        foreach (var endpoint in app.Services.GetServices<IEndpoint>())
        {
            endpoint.MapEndpoint(app);
        }

        return app;
    }
}
