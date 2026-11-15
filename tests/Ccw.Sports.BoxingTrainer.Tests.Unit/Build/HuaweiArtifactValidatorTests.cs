using System.Diagnostics;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Build;

/// <summary>
/// Runs the Huawei artifact gate's executable regression suite from the normal solution test run.
/// The Python cases exercise package-graph and merged-manifest fixtures through the real command-line
/// validator, independently of a device or a preceding Huawei build.
/// </summary>
[TestFixture]
public sealed class HuaweiArtifactValidatorTests
{
    [Test]
    public async Task Validator_RejectsGmsAndFirebaseArtifactsAndAllowsGmsFreeBuilds()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", ".."));
        var start = new ProcessStartInfo("python3")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in new[] { "-m", "unittest", "discover", "-s", "scripts", "-p", "test_validate_huawei_artifacts.py" })
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start Python 3 artifact tests.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("Huawei artifact-validator tests exceeded 30 seconds.");
        }
        Assert.That(process.ExitCode, Is.Zero, await stdout + await stderr);
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
