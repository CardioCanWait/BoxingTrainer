using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Verifies that every supported (CcwStoreFlavor, CcwAdsMode, CcwEnvironment) build matrix combination
/// compiles successfully and that an invalid CcwEnvironment value fails the build with a descriptive message.
/// Catches compilation errors and configuration breakages in conditional code paths that are not active in
/// the default developer configuration. Runs sequentially without parallel test execution to prevent concurrent
/// MSBuild processes from conflicting over intermediate artifacts.
/// Marked as Explicit and ManualOnly because each test invocation performs a complete Android build via dotnet CLI.
/// Run on demand via:
/// <c>dotnet test tests/Ccw.Boxing.BoxingTrainer.Tests.Architecture --filter "FullyQualifiedName~BuildMatrixFixture"</c>.
/// </summary>
[TestFixture, Parallelizable(ParallelScope.None)]
[Explicit("Full Android builds per flavor; run manually before changing conditional build code.")]
[Category("ManualOnly")]
public sealed class BuildMatrixFixture
{
    private static readonly string MauiCsprojPath = Path.GetFullPath(
        Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "..",
            "src", "Ccw.Boxing.BoxingTrainer.Maui",
            "Ccw.Boxing.BoxingTrainer.Maui.csproj"));

    private static IEnumerable<(string Store, string Ads, string Tfm)> Combinations()
    {
        yield return ("Google", "Disabled", "net10.0-android");
        yield return ("Google", "AdMob", "net10.0-android");
        yield return ("Huawei", "Disabled", "net10.0-android");
        yield return ("Huawei", "Huawei", "net10.0-android");
        // Additional store/ads combinations can be enabled as their platform providers are configured.
        // yield return ("Samsung", "Disabled", "net10.0-android");
        // yield return ("Samsung", "AdMob",    "net10.0-android");
        // yield return ("Apple",   "Disabled", "net10.0-ios");
    }

    private static readonly string[] Environments = ["Dev", "Prod"];

    private static IEnumerable<TestCaseData> AllCombinations()
    {
        foreach (var (store, ads, tfm) in Combinations())
        {
            foreach (var environment in Environments)
            {
                yield return new TestCaseData(store, ads, tfm, environment).SetName($"{store}_{ads}_{environment}");
            }
        }
    }

    [TestCaseSource(nameof(AllCombinations))]
    public void BuildSucceeds(string storeFlavor, string adsMode, string tfm, string environment)
    {
        var (exitCode, output) = Run(
            $"build \"{MauiCsprojPath}\" -f {tfm} " +
            $"-p:CcwStoreFlavor={storeFlavor} -p:CcwAdsMode={adsMode} -p:CcwEnvironment={environment} " +
            "-nodeReuse:false -v q --nologo");
        Assert.That(exitCode, Is.EqualTo(0), output);
    }

    [Test]
    public void BuildFailsWithClearMessageWhenEnvironmentIsInvalid()
    {
        var (exitCode, output) = Run(
            $"build \"{MauiCsprojPath}\" -f net10.0-android " +
            "-p:CcwStoreFlavor=Google -p:CcwAdsMode=AdMob -p:CcwEnvironment=Staging " +
            "-nodeReuse:false -v q --nologo");
        Assert.That(exitCode, Is.Not.EqualTo(0), output);
        Assert.That(output, Does.Contain("CcwEnvironment must be set to 'Dev' or 'Prod'"));
    }

    private static (int ExitCode, string Output) Run(string arguments)
    {
        var output = new StringBuilder();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            }
        };
        process.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return (process.ExitCode, output.ToString());
    }
}
