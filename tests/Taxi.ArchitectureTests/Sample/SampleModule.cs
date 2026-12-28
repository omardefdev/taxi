using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Taxi.Persistence;

// A module that breaks the rules of the layers on purpose. TypeRulesTests expects each violation,
// so that ARCH-4, ARCH-5, ARCH-8, ARCH-10, ARCH-13 and ARCH-14 cannot go silent.
namespace Taxi.ArchitectureTests.Sample.Domain
{
    public class CleanEntity;

    // One function may set the state. The rule finds the second place, and the constructor.
    public class SampleTrip(int first)
    {
        public int State { get; private set; } = first;

        public void Move() => State = 1;

        public async Task SecondPlace()
        {
            await Task.Yield();
            State = 2;
        }
    }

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

    public class DomainUsesPersistence
    {
        public static string Schema() => ModuleSchema.Of("Sample");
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

    public class ApplicationUsesDatabase
    {
        public static Task<int> SaveAsync(DbContext context) => context.SaveChangesAsync();
    }

    // Two ways to name the client of the fast store: a type inside a signature, and a catch clause.
    public class ApplicationUsesStore
    {
        public static IReadOnlyList<Lazy<RedisValue[]>> Values() => [];

        public static async Task<bool> TryAsync(Func<Task> work)
        {
            try
            {
                await work();
                return true;
            }
            catch (RedisTimeoutException)
            {
                return false;
            }
        }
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

    // Three ways that change a state past its type, and one question that changes nothing.
    public class TripWriter
    {
        public static Task<int> ByUpdateAsync(IQueryable<Domain.SampleTrip> trips) =>
            trips.ExecuteUpdateAsync(set => set.SetProperty(trip => trip.State, 4));

        public static void ByEntry(DbContext context, Domain.SampleTrip trip) => context.Entry(trip).Property(row => row.State).CurrentValue = 5;

        public static string BySql() => "UPDATE trips.trips SET state = 'Completed'";

        public static IQueryable<Domain.SampleTrip> Ask(IQueryable<Domain.SampleTrip> trips) => trips.Where(trip => trip.State == 1);
    }

    // A layer that may store data, and still may not read the clock.
    public class ClockReader(TimeProvider clock)
    {
        public static DateTimeOffset Now() => DateTimeOffset.UtcNow;

        public static async Task<DateTime> Delayed()
        {
            await Task.Yield();
            return DateTime.Now;
        }

        public static Guid Id() => Guid.CreateVersion7();

        public static long Ticks() => Stopwatch.GetTimestamp();

        public static TimeProvider System() => TimeProvider.System;

        // The right way: neither line is a violation.
        public DateTimeOffset GivenTime() => clock.GetUtcNow();

        public Guid GivenId() => Guid.CreateVersion7(clock.GetUtcNow());

        public static string Schema(DbContext context) => context.Model.ToString() + ModuleSchema.Of("Sample");
    }
}

namespace Taxi.ArchitectureTests.Sample.Api
{
    public class Controller
    {
        public Application.CleanService? Service { get; init; }
    }

    // Two ways to name SignalR: a type in a signature, and a call of a method in the namespace of somebody else.
    public class OwnHub : Hub
    {
        public IHubContext<OwnHub>? Hub { get; init; }

        public static void Map(IEndpointRouteBuilder endpoints) => endpoints.MapHub<OwnHub>("/hub");
    }

    public class ApiUsesInfrastructure
    {
        public static Type Used() => typeof(Infrastructure.Store);
    }

    public class ApiUsesPersistence
    {
        public static string Schema() => ModuleSchema.Of("Sample");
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
