using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Taxi.Host.Errors;
using Taxi.Host.Requests;
using Taxi.Shared.Api;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Host.OpenApi;

/// <summary>
/// The description of <c>/api/v1</c> in OpenAPI. The Dart client is generated from it, so it holds
/// what the endpoints do not say themselves: the headers, the errors, and the primitives.
/// </summary>
internal static class DescriptionServices
{
    public const string DocumentName = "v1";

    /// <summary>The name of the way in which a session is sent.</summary>
    private const string Session = "session";

    private const string VersionForm = @"^(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})$";

    public static void AddDescription(this IServiceCollection services) => services.AddOpenApi(DocumentName, options =>
    {
        // The generators for Dart know this version best.
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
        options.ShouldInclude = description => PathOf(description.RelativePath)
            .StartsWithSegments(ApiRoutes.Prefix, StringComparison.OrdinalIgnoreCase);
        options.AddSchemaTransformer(DescribePrimitives);
        options.AddOperationTransformer(DescribeOperation);
        options.AddDocumentTransformer(DescribeDocument);
    });

    private static PathString PathOf(string? relativePath) => new("/" + relativePath);

    private static Task DescribeDocument(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new()
        {
            Title = "Taxi",
            Version = DocumentName,
            Description = "The interface of the rider app and the driver app. The rules are in docs/spec/02-conventions.md.",
        };

        document.AddComponent(Session, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = CallerMiddleware.Scheme.ToLowerInvariant(),
            BearerFormat = "JWT",
            Description = "The access token of a sign-in or of a refresh, in the header Authorization after the word Bearer.",
        });
        SimplifyOptionalReferences(document);

        // The address of the server that made the description is no part of the interface.
        document.Servers?.Clear();
        document.Tags = document.Paths
            .Select(path => GroupOf(path.Key)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
            .Select(group => new OpenApiTag { Name = group }).ToHashSet();
        return Task.CompletedTask;
    }

    /// <summary>
    /// The framework writes a property that can be null and has a schema of its own as "one of nothing
    /// and the schema". The generators for Dart know the form with <c>nullable</c>.
    /// </summary>
    private static void SimplifyOptionalReferences(OpenApiDocument document)
    {
        foreach (var schema in document.Components?.Schemas?.Values.OfType<OpenApiSchema>() ?? [])
        {
            foreach (var (name, property) in schema.Properties?.ToList() ?? [])
            {
                if (property.OneOf is { Count: 2 } either && either.OfType<OpenApiSchemaReference>().SingleOrDefault() is { } reference)
                {
                    schema.Properties![name] = new OpenApiSchema { Type = JsonSchemaType.Null, AllOf = [reference] };
                }
            }
        }
    }

    private static async Task DescribeOperation(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var path = PathOf(context.Description.RelativePath);
        operation.Tags = new HashSet<OpenApiTagReference> { new(GroupOf(path), context.Document) };

        operation.Parameters ??= [];
        operation.Parameters.Add(Header(
            "Accept-Language", "The language of the texts for people. Another value means ar.", required: false, Names("ar", "en")));
        if (AppPathMiddleware.IsAppPath(path)
            || context.Description.ActionDescriptor.EndpointMetadata.OfType<RequiredAppHeaders>().Any())
        {
            operation.Parameters.Add(Header(
                AppHeaders.App, "The app that asks.", required: true, Names(Enum.GetValues<AppKind>().Select(AppHeaders.NameOf))));
            operation.Parameters.Add(Header(
                AppHeaders.Version, "The version of the app, for example 1.2.0.", required: true, Text(VersionForm)));
            operation.Parameters.Add(Header(
                AppHeaders.Platform, "Where the app runs.", required: true, Names(Enum.GetValues<AppPlatform>().Select(AppHeaders.NameOf))));
        }

        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<RequiredIdempotencyKey>().Any())
        {
            operation.Parameters.Add(Header(
                IdempotencyRules.HeaderName,
                "A key for one press of a button. The same request with the same key gets the first answer again.",
                required: true,
                new() { Type = JsonSchemaType.String, Format = "uuid" }));
        }

        if (CallerMiddleware.RuleOf(path, context.Description.ActionDescriptor.EndpointMetadata) is not null)
        {
            operation.Security = [new() { [new OpenApiSecuritySchemeReference(Session, context.Document)] = [] }];
        }

        operation.Responses ??= [];
        operation.Responses["default"] = new OpenApiResponse
        {
            Description = "Every answer that is not a success. The app decides by the code.",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [ProblemDocument.MediaType] = new() { Schema = await DescribeProblemAsync(context, cancellationToken) },
            },
        };
    }

    /// <summary>The body of an error, as one schema with a name that every operation refers to.</summary>
    private static async Task<IOpenApiSchema> DescribeProblemAsync(
        OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var document = context.Document!;
        if (document.Components?.Schemas?.ContainsKey(nameof(ProblemDocument)) is not true)
        {
            var problem = await context.GetOrCreateSchemaAsync(typeof(ProblemDocument), null, cancellationToken);
            var field = await context.GetOrCreateSchemaAsync(typeof(ProblemField), null, cancellationToken);
            document.AddComponent(nameof(ProblemField), field);
            ((OpenApiSchema)problem.Properties!["errors"]).AdditionalProperties = new OpenApiSchema
            {
                Type = JsonSchemaType.Array,
                Items = new OpenApiSchemaReference(nameof(ProblemField), document),
            };
            document.AddComponent(nameof(ProblemDocument), problem);
        }

        return new OpenApiSchemaReference(nameof(ProblemDocument), document);
    }

    /// <summary>The first part of the path after the prefix, for example <c>rider</c>.</summary>
    private static string GroupOf(PathString path) => path.Value![ApiRoutes.Prefix.Length..].Split('/')[1];

    /// <summary>A type with a converter of its own has no properties that a generator of schemas could see.</summary>
    private static Task DescribePrimitives(
        OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if ((Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type).IsEnum)
        {
            // The framework names the values and not their type. When a property that can be null speaks of the
            // enumeration first, null stands among its values. The property itself says that it can be null.
            schema.Type = JsonSchemaType.String;
            schema.Enum = [.. schema.Enum?.Where(value => value is not null) ?? []];
        }
        else if (context.JsonTypeInfo.Type == typeof(DateTimeOffset))
        {
            // The framework names the format and not the type.
            schema.Type = JsonSchemaType.String;
        }
        else if (context.JsonTypeInfo.Type == typeof(DateTimeOffset?))
        {
            schema.Type = JsonSchemaType.String | JsonSchemaType.Null;
        }
        else if (context.JsonTypeInfo.Type == typeof(Money))
        {
            schema.Type = JsonSchemaType.Object;
            schema.Description = "An amount with its currency. The amount is a text, because a number could lose digits.";
            schema.Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["amount"] = Text(@"^-?[0-9]{1,16}(\.[0-9]{1,2})?$"),
                ["currency"] = Text("^[A-Z]{3}$"),
            };
            schema.Required = new HashSet<string> { "amount", "currency" };
        }
        else if (context.JsonTypeInfo.Type == typeof(GeoPoint))
        {
            schema.Type = JsonSchemaType.Object;
            schema.Description = "A place in WGS84, in degrees with six decimals.";
            schema.Properties = new Dictionary<string, IOpenApiSchema> { ["lat"] = Degrees("90"), ["lng"] = Degrees("180") };
            schema.Required = new HashSet<string> { "lat", "lng" };
        }

        return Task.CompletedTask;
    }

    private static OpenApiParameter Header(string name, string description, bool required, OpenApiSchema schema) => new()
    {
        Name = name,
        In = ParameterLocation.Header,
        Description = description,
        Required = required,
        Schema = schema,
    };

    private static OpenApiSchema Text(string pattern) => new() { Type = JsonSchemaType.String, Pattern = pattern };

    private static OpenApiSchema Names(params IEnumerable<string> names) => new()
    {
        Type = JsonSchemaType.String,
        Enum = [.. names.Select(name => System.Text.Json.Nodes.JsonValue.Create(name))],
    };

    private static OpenApiSchema Degrees(string limit) => new()
    {
        Type = JsonSchemaType.Number,
        Format = "double",
        Minimum = "-" + limit,
        Maximum = limit,
    };
}
