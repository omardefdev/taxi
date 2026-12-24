using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.Extensions.Hosting;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>The mark of a controller whose pages exist in <c>Development</c> only. Elsewhere their addresses are unknown.</summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class OnlyInDevelopmentAttribute : Attribute;

/// <summary>Takes the marked controllers out before the server has any address for them.</summary>
internal sealed class PagesOfDevelopment(IHostEnvironment environment) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        if (environment.IsDevelopment())
        {
            return;
        }

        foreach (var controller in application.Controllers.Where(one => one.Attributes.OfType<OnlyInDevelopmentAttribute>().Any()).ToList())
        {
            application.Controllers.Remove(controller);
        }
    }
}
