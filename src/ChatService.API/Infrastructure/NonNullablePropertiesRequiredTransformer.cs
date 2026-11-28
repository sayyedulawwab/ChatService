using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ChatService.API.Infrastructure;

/// <summary>
/// Marks every property that can't be null as required. Without it, value types (ids, dates, counts)
/// are optional in the document, and a client generated from it has to treat every id as possibly missing.
/// </summary>
internal sealed class NonNullablePropertiesRequiredTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (schema.Properties is not { Count: > 0 })
        {
            return Task.CompletedTask;
        }

        foreach ((string name, IOpenApiSchema property) in schema.Properties)
        {
            if (!IsNullable(property))
            {
                schema.Required ??= new HashSet<string>(StringComparer.Ordinal);
                schema.Required.Add(name);
            }
        }

        return Task.CompletedTask;
    }

    private static bool IsNullable(IOpenApiSchema property) =>
        property.Type?.HasFlag(JsonSchemaType.Null) == true
        || property.OneOf?.Any(option => option.Type == JsonSchemaType.Null) == true
        || property.AnyOf?.Any(option => option.Type == JsonSchemaType.Null) == true;
}
