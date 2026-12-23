using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>Shows a failure in the layout of the panel, also where no controller has run.</summary>
internal sealed class PanelErrorPage(
    IActionResultExecutor<ViewResult> views, IModelMetadataProvider metadata, PanelView panel) : IPanelErrorPage
{
    public Task WriteAsync(HttpContext context, AppException failure, string traceId)
    {
        if (!HttpMethods.IsGet(context.Request.Method))
        {
            panel.ReturnTo = PanelRoutes.Home;
        }

        var page = new ViewResult
        {
            ViewName = "Failure",
            StatusCode = failure.Error.Status,
            ViewData = new ViewDataDictionary<PanelFailure>(metadata, new ModelStateDictionary())
            {
                Model = new(failure.Error.Title, failure.Error.Detail, traceId),
            },
        };
        return views.ExecuteAsync(new(context, new RouteData(), new ActionDescriptor()), page);
    }
}
