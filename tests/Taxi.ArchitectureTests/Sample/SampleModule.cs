using Microsoft.AspNetCore.Http;

// A module that breaks the rules of the layers on purpose. TypeRulesTests expects each violation,
// so that ARCH-4 and ARCH-5 cannot go silent while the layers of the real modules are empty.
namespace Taxi.ArchitectureTests.Sample.Domain
{
    public class CleanEntity;

    public class DomainUsesInfrastructure
    {
        public static int Read() => Infrastructure.Store.Load();
    }

    public class DomainCatchesInfrastructure
    {
        public static async Task RunAsync(Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (Infrastructure.StoreException)
            {
                await Task.Yield();
            }
        }
    }

    public class DomainUsesWeb
    {
        public static string Read(HttpContext context) => context.TraceIdentifier;
    }
}

namespace Taxi.ArchitectureTests.Sample.Application
{
    public class CleanService
    {
        public Domain.CleanEntity? Entity { get; init; }
    }

    public class ApplicationUsesApi
    {
        public IReadOnlyList<Api.Controller> Controllers { get; init; } = [];
    }
}

namespace Taxi.ArchitectureTests.Sample.Infrastructure
{
    public class Store
    {
        public Application.CleanService? Service { get; init; }

        public static int Load() => 1;
    }

    public class StoreException : Exception;

    public class InfrastructureUsesApi
    {
        public static async Task<object> CreateAsync()
        {
            await Task.Yield();
            return new Api.Controller();
        }
    }
}

namespace Taxi.ArchitectureTests.Sample.Api
{
    public class Controller
    {
        public Application.CleanService? Service { get; init; }
    }

    public class ApiUsesInfrastructure
    {
        public static Type Used() => typeof(Infrastructure.Store);
    }
}

namespace Taxi.ArchitectureTests.Sample
{
    public class SampleModule
    {
        public Infrastructure.Store? Store { get; init; }
    }

    public class Helper;
}
