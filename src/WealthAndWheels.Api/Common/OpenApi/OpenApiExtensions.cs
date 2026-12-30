using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.OpenApi;

namespace WealthAndWheels.Api.Common.OpenApi;

public static class OpenApiExtensions
{
    /// <summary>
    /// True when the build has started the app only to describe its API. Startup work that touches the
    /// database must be skipped then: a build must never connect to, migrate or seed a database.
    /// </summary>
    public static bool IsDescribingApi { get; } =
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    /// <summary>
    /// Describes the API for the generated web client. Used at build time only (see the .csproj):
    /// no OpenAPI endpoint is mapped.
    /// </summary>
    public static IServiceCollection AddApiDescription(this IServiceCollection services)
    {
        // Numbers are JSON numbers, never strings. Otherwise the client can't type them as "number".
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

        return services.AddOpenApi(options => options.AddSchemaTransformer((schema, _, _) =>
        {
            // Comments have the line endings of the source file, which differ between systems.
            schema.Description = schema.Description?.ReplaceLineEndings("\n");

            // An optional enum has null as one of its values. The client's generator doesn't understand that.
            if (schema.Enum?.Contains(null!) == true)
            {
                schema.Enum = [.. schema.Enum.Where(value => value is not null)];
            }

            // Without this, the client's types accept any property name, so typos aren't caught.
            if (schema.Type?.HasFlag(JsonSchemaType.Object) == true && schema.AdditionalProperties is null)
            {
                schema.AdditionalPropertiesAllowed = false;
            }

            return Task.CompletedTask;
        }));
    }
}
