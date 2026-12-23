using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>What a driver sees of the own account. It is no record, because it has a name.</summary>
internal sealed class DriverProfile
{
    public required string Name { get; init; }

    public required Language Language { get; init; }

    public static DriverProfile Of(Driver driver) => new() { Name = driver.Name, Language = driver.Language };
}

/// <summary>The accounts of the drivers. Staff create them, and a driver changes only the language.</summary>
internal sealed class Drivers(IUnitOfWork work, IAccountStore accounts, ISettings settings, TimeProvider clock) : IDriverAccounts
{
    public async Task<Guid> CreateAsync(string? phone, string? name, Language language, CancellationToken cancellationToken)
    {
        var validation = new Validation();
        var number = TypedInput.Phone(phone, await settings.GetAsync(AuthSettings.PhonePrefix, cancellationToken), validation);
        var person = TypedInput.Name(name, validation);
        validation.ThrowIfAny();
        return await work.RunAsync<Guid>(
            number,
            async () =>
            {
                if (await accounts.FindAsync(AccountKind.Driver, number!, cancellationToken) is not null)
                {
                    throw new AppException(IdentityErrors.DriverExists);
                }

                var driver = Driver.Create(number!, person!, language, clock.GetUtcNow());
                accounts.Add(driver);
                return driver.Id;
            },
            cancellationToken);
    }

    public async Task<DriverProfile> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        DriverProfile.Of(await accounts.GetDriverAsync(caller.AccountId, cancellationToken));

    /// <summary>Changes the language, when one is given.</summary>
    public Task<DriverProfile> ChangeAsync(Caller caller, Language? language, CancellationToken cancellationToken) =>
        work.RunAsync<DriverProfile>(
            null,
            async () =>
            {
                var driver = await accounts.LockDriverAsync(caller.AccountId, cancellationToken);
                driver.Speak(language ?? driver.Language);
                return DriverProfile.Of(driver);
            },
            cancellationToken);
}
