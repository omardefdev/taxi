using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Taxi.Modules.Identity.Application.Secrets;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// The keys that the server gets from its configuration, each base64 of at least 32 random bytes. A
/// use has a key that is in force, <c>Current</c>, and for the time of a change the one before it,
/// <c>Previous</c>. No message repeats a value, because it could be most of a key.
/// </summary>
internal static class ConfiguredKeys
{
    /// <summary>Signs the tokens of the apps.</summary>
    public const string Signing = "Identity:SigningKeys";

    /// <summary>Encrypts the key ring of the panel.</summary>
    public const string Panel = "Identity:PanelKeys";

    /// <summary>A shorter key is refused.</summary>
    public const int Bytes = 32;

    /// <summary>The key in force, and after it the one before, when there is one.</summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="environment">In <c>Development</c> a missing key comes from a file of the user.</param>
    /// <param name="use"><see cref="Signing"/> or <see cref="Panel"/>.</param>
    /// <param name="developmentFile">That file.</param>
    public static IReadOnlyList<byte[]> Read(
        IConfiguration configuration, IHostEnvironment environment, string use, string developmentFile)
    {
        var current = Find(configuration, use + ":Current");
        if (current is null)
        {
            current = environment.IsDevelopment()
                ? DevelopmentKey.ReadOrCreate(developmentFile)
                : throw new InvalidOperationException($"The setting {use}:Current is missing. See docs/dev/README.md.");
        }

        return Find(configuration, use + ":Previous") is { } previous ? [current, previous] : [current];
    }

    private static byte[]? Find(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } text
            ? Decode(text) ?? throw new InvalidOperationException(
                $"The setting {name} is no base64 of at least {Bytes} bytes. See docs/dev/README.md.")
            : null;

    internal static byte[]? Decode(string text)
    {
        var bytes = new byte[text.Length];
        return Convert.TryFromBase64String(text.Trim(), bytes, out var written) && written >= Bytes
            ? bytes[..written]
            : null;
    }
}

/// <summary>
/// A key of a developer, in a file of the user outside the repository. The first start creates it,
/// and it stays, so that a session survives a restart of the server.
/// </summary>
internal static class DevelopmentKey
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        "taxi-development");

    public static string SigningFile { get; } = Path.Combine(Folder, "signing-key");

    public static string PanelFile { get; } = Path.Combine(Folder, "panel-key");

    public static byte[] ReadOrCreate(string file)
    {
        // Two servers that start together must not each create a key. A move that spares an existing file
        // is not enough: on Linux it looks first and moves then, and the later server would win.
        using var oneAtATime = new Mutex(initiallyOwned: false, "taxi-development-signing-key");
        try
        {
            oneAtATime.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // The other server ended in the middle. The turn is ours, and its file is complete or missing.
        }

        try
        {
            if (!File.Exists(file))
            {
                Create(file);
            }
        }
        finally
        {
            oneAtATime.ReleaseMutex();
        }

        return ConfiguredKeys.Decode(File.ReadAllText(file))
            ?? throw new InvalidOperationException($"{file} holds no key. Delete it, and the next start creates a new one.");
    }

    /// <summary>The file appears complete or not at all.</summary>
    private static void Create(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var draft = $"{file}.{Guid.NewGuid():N}";
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            // On Windows the folder of the user is closed to others already.
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using (var writer = new StreamWriter(draft, options))
        {
            writer.Write(Convert.ToBase64String(RandomNumberGenerator.GetBytes(ConfiguredKeys.Bytes)));
        }

        File.Move(draft, file);
    }
}

/// <summary>Reads the keys when the server starts, so that a server without a key does not start at all.</summary>
internal sealed class ConfiguredKeyCheck(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        services.GetRequiredService<IdentityKeys>();
        services.GetRequiredService<PanelKeyCipher>();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
