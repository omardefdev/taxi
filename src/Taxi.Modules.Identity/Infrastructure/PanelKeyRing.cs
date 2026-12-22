using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// Keeps the key ring of the framework in <c>identity.panel_keys</c>, so that all servers share it and
/// it survives a restart. The framework asks for it at the start and once a day, and waits for the
/// answer on its thread.
/// </summary>
internal sealed class PanelKeyRing(IServiceScopeFactory scopes, PanelKeyCipher cipher, TimeProvider clock) : IXmlRepository
{
    /// <summary>
    /// Reads all entries. One that was written with the key before is written again with the key in
    /// force, so that the old key can go after the change.
    /// </summary>
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var scope = scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var ring = new List<XElement>();
        foreach (var stored in context.PanelKeys.AsNoTracking().OrderBy(key => key.CreatedAt).ToList())
        {
            var entry = XElement.Parse(stored.Xml);
            if (Renew(entry))
            {
                context.Database.ExecuteSql(
                    $"UPDATE identity.panel_keys SET xml = {Text(entry)} WHERE id = {stored.Id} AND xml = {stored.Xml}");
            }

            ring.Add(entry);
        }

        return ring;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var scope = scopes.CreateScope();
        var now = clock.GetUtcNow();
        scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.ExecuteSql(
            $"INSERT INTO identity.panel_keys (id, name, xml, created_at) VALUES ({Guid.CreateVersion7(now)}, {friendlyName}, {Text(element)}, {now})");
    }

    private bool Renew(XElement entry)
    {
        var isRenewed = false;
        foreach (var secret in entry.Descendants(PanelKeyCipher.Element).ToList())
        {
            var opened = cipher.Open(secret, out var isCurrent);
            if (!isCurrent)
            {
                secret.ReplaceWith(cipher.Seal(opened));
                isRenewed = true;
            }
        }

        return isRenewed;
    }

    private static string Text(XElement element) => element.ToString(SaveOptions.DisableFormatting);
}

internal static class PanelKeyServices
{
    /// <summary>The key ring that protects the cookies and the forms of the panel, and the secrets of staff.</summary>
    public static void AddPanelKeys(this IServiceCollection services)
    {
        // A fixed name, because the default is the folder of the server, and another server has another one.
        services.AddDataProtection().SetApplicationName("taxi");
        services.AddSingleton<PanelKeyRing>();
        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider => new ConfigureOptions<KeyManagementOptions>(options =>
        {
            options.XmlRepository = provider.GetRequiredService<PanelKeyRing>();
            options.XmlEncryptor = new PanelKeyEncryptor(provider.GetRequiredService<PanelKeyCipher>());
        }));
    }
}
