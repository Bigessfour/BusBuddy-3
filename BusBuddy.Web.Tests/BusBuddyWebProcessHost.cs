using System.Diagnostics;

namespace BusBuddy.Web.Tests;

/// <summary>Runs the web app in a child process so Playwright hits real Kestrel (WebApplicationFactory stays on TestServer).</summary>
internal sealed class BusBuddyWebProcessHost : IAsyncDisposable
{
    private Process? _process;
    private readonly StringWriter _logs = new();

    public required string BaseAddress { get; init; }

    public static async Task<BusBuddyWebProcessHost> StartAsync(
        string baseAddress,
        string connectionString,
        string dataProtectionDir)
    {
        var outputDir = FindWebAppOutputDirectory();
        var dllPath = Path.Combine(outputDir, "BusBuddy.Web.dll");
        if (!File.Exists(dllPath))
        {
            throw new FileNotFoundException("Build BusBuddy.Web before running Playwright integration tests.", dllPath);
        }

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"exec \"{dllPath}\" --urls \"{baseAddress}\"",
            WorkingDirectory = outputDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["ConnectionStrings__BusBuddy"] = connectionString;
        psi.Environment["BusBuddy__DataProtectionKeysPath"] = dataProtectionDir;
        psi.Environment["BusBuddy__UseHttpsRedirection"] = "false";
        psi.Environment["SYNCFUSION_BUS_BUDDY"] = Environment.GetEnvironmentVariable("SYNCFUSION_BUS_BUDDY")
            ?? "ci-placeholder-not-a-real-license";

        CopyIfSet(psi.Environment, "BOOTSTRAP_ADMIN_EMAIL");
        CopyIfSet(psi.Environment, "BOOTSTRAP_ADMIN_PASSWORD");
        CopyIfSet(psi.Environment, "BOOTSTRAP_TENANT_SLUG");
        CopyIfSet(psi.Environment, "BUSBUDDY_DATA_PROTECTION_KEYS_PATH");

        var host = new BusBuddyWebProcessHost { BaseAddress = baseAddress };
        host._process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start BusBuddy.Web process for Playwright.");

        host._process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                host._logs.WriteLine(e.Data);
            }
        };
        host._process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                host._logs.WriteLine(e.Data);
            }
        };
        host._process.BeginOutputReadLine();
        host._process.BeginErrorReadLine();

        await WaitUntilReachableAsync(baseAddress);

        if (host._process.HasExited)
        {
            throw new InvalidOperationException(
                $"BusBuddy.Web exited before Playwright tests (code {host._process.ExitCode}).\n{host._logs}");
        }

        return host;
    }

    private static string FindWebAppOutputDirectory()
    {
        var fromTestBin = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "BusBuddy.Web", "bin", "Release", "net10.0"));
        if (File.Exists(Path.Combine(fromTestBin, "BusBuddy.Web.dll")))
        {
            return fromTestBin;
        }

        var fromRepoRoot = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "BusBuddy.Web", "bin", "Release", "net10.0"));
        if (File.Exists(Path.Combine(fromRepoRoot, "BusBuddy.Web.dll")))
        {
            return fromRepoRoot;
        }

        throw new DirectoryNotFoundException(
            $"Could not locate BusBuddy.Web.dll under {fromTestBin} or {fromRepoRoot}.");
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is null || _process.HasExited)
        {
            return;
        }

        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Best effort shutdown after test.
        }

        await _process.WaitForExitAsync().ConfigureAwait(false);
    }

    public string GetLogs() => _logs.ToString();

    private static void CopyIfSet(IDictionary<string, string?> env, string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (!string.IsNullOrEmpty(value))
        {
            env[name] = value;
        }
    }

    private static async Task WaitUntilReachableAsync(string baseAddress)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        for (var attempt = 0; attempt < 180; attempt++)
        {
            try
            {
                var response = await client.GetAsync($"{baseAddress}/account/signin");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(100);
        }

        throw new InvalidOperationException($"BusBuddy.Web did not become reachable at {baseAddress}.");
    }
}