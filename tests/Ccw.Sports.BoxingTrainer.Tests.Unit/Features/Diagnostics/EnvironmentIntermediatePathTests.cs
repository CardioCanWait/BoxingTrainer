using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Diagnostics;

/// <summary>
/// Guards the per-environment intermediate-output tree (CFGT-0020). The pipeline compiles the app as Dev in the shared
/// Build step and the store pack steps publish it as Prod from a copy of that workspace; if both shared one
/// <c>_obj</c> tree, incremental Android targets reused the Dev manifest and resources and the Prod AAB carried the
/// <c>.dev</c> package (Google Play rejected it: "APK has the wrong package name"). The behaviour itself was verified by
/// building Dev and then Prod in one tree; this test only prevents the environment segment from being dropped.
/// </summary>
[TestFixture]
public sealed class EnvironmentIntermediatePathTests
{
    [Test]
    public void BaseIntermediateOutputPath_ContainsTheEnvironmentSegment()
    {
        var props = File.ReadAllText(Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "Directory.Build.props")));

        Assert.That(props, Does.Contain("<_CcwEnvironmentSegment>$(CcwEnvironment)</_CcwEnvironmentSegment>"));
        Assert.That(props, Does.Contain("<BaseIntermediateOutputPath>$(_CcwIntermediateRoot)$(_CcwEnvironmentSegment)\\$(_CcwFlavorIntermediate)$(MSBuildProjectName)\\</BaseIntermediateOutputPath>"));
    }
}
