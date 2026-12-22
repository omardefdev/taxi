using Taxi.Shared.Errors;
using Taxi.Shared.Settings;

namespace Taxi.Host.Requests;

/// <summary>Refuses a request of a feature whose flag is off (C-12 BR-3), before anything of the endpoint runs.</summary>
internal sealed class FeatureMiddleware(RequestDelegate next, ISettings settings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        foreach (var feature in context.GetEndpoint()?.Metadata.GetOrderedMetadata<RequiredFeature>() ?? [])
        {
            if (!await settings.GetAsync(feature.Flag, context.RequestAborted))
            {
                throw new AppException(CommonErrors.FeatureDisabled);
            }
        }

        await next(context);
    }
}
