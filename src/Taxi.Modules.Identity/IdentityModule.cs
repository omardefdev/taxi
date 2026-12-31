using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Taxi.Modules.Identity.Api;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Application.Staff;
using Taxi.Modules.Identity.Domain;
using Taxi.Modules.Identity.Infrastructure;
using Taxi.Persistence;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity;

/// <summary>Accounts of riders, drivers and staff, verification codes, sessions, roles, consent and the deletion of an account.</summary>
public sealed class IdentityModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Identity;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityDbContext>(Name);
        services.AddSettings(AuthSettings.All);
        services.AddSettings(AddressSettings.All);

        services.AddSingleton(provider => new IdentityKeys(
            [.. ReadKeys(provider, ConfiguredKeys.Signing, DevelopmentKey.SigningFile).Select(key => new KeySet(key))]));
        services.AddSingleton(provider => new PanelKeyCipher(ReadKeys(provider, ConfiguredKeys.Panel, DevelopmentKey.PanelFile)));
        // The check comes first, so that a missing key stops the start before anything uses it.
        services.AddHostedService<ConfiguredKeyCheck>();
        services.AddPanelKeys();
        services.AddSingleton<CodeHashes>();
        services.AddSingleton<AccessTokens>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAccountStore, AccountStore>();
        services.AddScoped<ICodeStore, CodeStore>();
        services.AddScoped<ISessionStore, SessionStore>();
        services.AddScoped<IPushTokenStore, PushTokenStore>();
        services.AddScoped<IDocumentStore, DocumentStore>();
        services.AddScoped<ISavedAddressStore, SavedAddressStore>();
        services.AddScoped<INumberFingerprintStore, NumberFingerprintStore>();
        services.AddSingleton<INumberKeys, NumberKeys>();
        services.AddSingleton(provider =>
        {
            var environment = provider.GetRequiredService<IHostEnvironment>();
            return new SampleRules(AreWritten: environment.IsDevelopment() || environment.IsStaging(), Count: !environment.IsProduction());
        });
        services.AddScoped<FirstRows>();
        services.AddHostedService<FirstRowWriter>();

        services.AddScoped<CodeRequests>();
        services.AddScoped<CodeUse>();
        services.AddScoped<SignIn>();
        services.AddScoped<Sessions>();
        services.AddScoped<Riders>();
        services.AddScoped<SavedAddresses>();
        services.AddScoped<Registration>();
        services.AddScoped<Documents>();
        services.AddScoped<SampleDocuments>();
        services.AddScoped<Consents>();
        services.AddScoped<NumberFingerprints>();
        services.AddScoped<AccountDeletion>();
        services.AddScoped<Drivers>();
        services.AddScoped<IDriverAccounts>(provider => provider.GetRequiredService<Drivers>());
        services.AddScoped<IDriverVehicles, DriverVehicles>();
        services.AddScoped<ICatalogUse, DriverVehicleUse>();
        services.AddScoped<IAccountSearch, AccountSearch>();
        services.AddScoped<ICallerCheck, CallerCheck>();
        services.AddScoped<ILiveSessions, LiveSessions>();
        services.AddScoped<PushTokens>();
        services.AddScoped<IAccountContacts, AccountContacts>();
        services.AddScoped<IFirstNames, FirstNames>();
        AddStaff(services);
    }

    private static IReadOnlyList<byte[]> ReadKeys(IServiceProvider provider, string use, string developmentFile) => ConfiguredKeys.Read(
        provider.GetRequiredService<IConfiguration>(), provider.GetRequiredService<IHostEnvironment>(), use, developmentFile);

    private static void AddStaff(IServiceCollection services)
    {
        services.AddScoped<IStaffStore, StaffStore>();
        services.AddScoped<IStaffAccounts, StaffAccounts>();
        services.AddScoped<IStaffRoles, StaffRoles>();
        services.AddScoped<IStaffSignIn, StaffSignIn>();
        services.AddScoped<IStaffSetup, StaffSetups>();
        services.AddScoped<IStaffSessions, StaffSessions>();
        services.AddScoped<StaffChecks>();
        services.AddSingleton<DecoyPassword>();

        services.AddIdentityCore<StaffCredentials>(options => PasswordRules.Apply(options.Password))
            .AddUserStore<StaffCredentialStore>()
            .AddPasswordValidator<CommonPasswords>()
            .AddTokenProvider<AuthenticatorTokenProvider<StaffCredentials>>(TokenOptions.DefaultAuthenticatorProvider);
        // The user name belongs to the account, which has its own rules.
        services.RemoveAll<IUserValidator<StaffCredentials>>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapAuth();
        endpoints.MapProfiles();
        endpoints.MapSavedAddresses();
        endpoints.MapDocuments();
        endpoints.MapAccountDeletion();
        endpoints.MapPushTokens();
    }
}
