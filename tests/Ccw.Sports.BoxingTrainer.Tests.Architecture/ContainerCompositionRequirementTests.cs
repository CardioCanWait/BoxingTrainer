using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Keeps the whole-container composition test in the app. That unit test builds the real platform-neutral service collection with
/// scope validation and resolves every registered service within a timeout, so a circular dependency (which can hang Microsoft DI
/// instead of throwing, as it did at startup on a device) fails in the test run. It only covers what is registered through
/// <c>AppServiceComposition</c>, so these rules also stop <c>MauiProgram</c> from registering services outside it.
/// </summary>
[TestFixture]
public sealed class ContainerCompositionRequirementTests
{
    [Test]
    public void UnitTests_KeepAContainerCompositionTestThatResolvesTheRealRegistrations()
    {
        var fixture = ReadUnitTestSource("ContainerCompositionTests.cs");

        Assert.That(fixture, Does.Contain("[TestFixture]"), "ContainerCompositionTests must be a test fixture");
        Assert.That(fixture, Does.Contain("AddPlatformNeutralServices("), "the test must build the app's real registrations");
        Assert.That(fixture, Does.Contain("ContainerResolution.FindFailures("), "the test must resolve every registered service");
        Assert.That(fixture, Does.Contain("DeliberateCircularDependency"), "the test must prove the check fails on a circular dependency");
    }

    [Test]
    public void ContainerResolution_ValidatesScopesAndAppliesATimeoutPerService()
    {
        var resolution = ReadUnitTestSource("ContainerResolution.cs");

        Assert.That(resolution, Does.Contain("ValidateScopes = true"));
        Assert.That(resolution, Does.Contain("ValidateOnBuild = true"));
        Assert.That(resolution, Does.Contain(".Wait(timeout)"), "each resolution must be bounded by a timeout");
    }

    [Test]
    public void MauiProgram_RegistersServicesOnlyThroughAppServiceComposition()
    {
        var startup = File.ReadAllText(Path.Combine(
            RepositoryRoot, "src", "Ccw.Sports.BoxingTrainer.Maui", "MauiProgram.cs"));

        var inlineRegistrations = startup.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("builder.Services.Add", StringComparison.Ordinal)
                           || line.StartsWith("builder.Services.TryAdd", StringComparison.Ordinal))
            .Where(line => !AllowedStartupCalls.Any(allowed => line.StartsWith(allowed, StringComparison.Ordinal)))
            .ToArray();
        Assert.That(inlineRegistrations, Is.Empty,
            "register services in AppServiceComposition (or the platform providers), so the container composition test covers them");
    }

    private static readonly string[] AllowedStartupCalls =
    [
        "builder.Services.AddFoundationAndLanguageServices(",
        "builder.Services.AddProviderPromptOptions(",
        "builder.Services.AddAppHeadServices(",
    ];

    private static string ReadUnitTestSource(string fileName)
    {
        var testsRoot = Path.Combine(RepositoryRoot, "tests");
        var unitTestsRoot = Directory.GetDirectories(testsRoot, "*.Tests.Unit").SingleOrDefault();
        Assert.That(unitTestsRoot, Is.Not.Null, "tests must contain exactly one *.Tests.Unit project");
        var matches = Directory.GetFiles(unitTestsRoot!, fileName, SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToArray();
        Assert.That(matches, Has.Length.EqualTo(1), $"the unit tests must contain exactly one {fileName}");
        return File.ReadAllText(matches[0]);
    }

    private static string RepositoryRoot => Path.GetFullPath(Path.Combine(
        TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));
}
