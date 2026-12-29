using System.Diagnostics;
using System.Text;

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// The server as a process of its own, for a run that ends by itself. A start that fails belongs
/// here and not in <see cref="TaxiHost"/>: the factory loses the reason when the server has
/// stopped before the factory asks it for its services.
/// </summary>
public static class HostProcess
{
    /// <summary>A server that is still running after this time was not meant to start.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>Runs the server with the arguments of its command line, and nothing of the machine's own settings.</summary>
    public static Task<(int ExitCode, string Output, string Errors)> RunAsync(params string[] arguments) => RunAsync("", arguments);

    /// <summary>The same for a command that reads its input. The input ends after this text.</summary>
    public static async Task<(int ExitCode, string Output, string Errors)> RunAsync(string input, string[] arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // A command that prints names writes them so. The others print letters that every page of codes has.
            StandardOutputEncoding = Encoding.UTF8,
            UseShellExecute = false,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        start.Environment.Remove("ConnectionStrings__Taxi");
        start.Environment.Remove("ConnectionStrings__Store");
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Taxi.Host.dll"));
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var patience = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        patience.CancelAfter(Patience);
        using var process = Process.Start(start)!;
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(patience.Token);
            var errors = process.StandardError.ReadToEndAsync(patience.Token);
            await process.StandardInput.WriteAsync(input.AsMemory(), patience.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(patience.Token);
            return (process.ExitCode, await output, await errors);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
