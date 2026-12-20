using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NUnit.Framework;
using System.Diagnostics;
using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>Checks that Home's real daily image pool contains unique, registered athlete and existing goal image assets.</summary>
[TestFixture]
public sealed class HomeCardImagePoolTests
{
    [Test]
    public void HomeCardImagePool_ContainsRegisteredAssetsAndSelectsDistinctSources()
    {
        var pool = WorkoutTexts.HomeCardImageSet(new DateOnly(2026, 12, 20), 8);
        var selected = WorkoutTexts.HomeCardImageSet(new DateOnly(2026, 12, 20), 5);
        var repositoryRoot = FindRepositoryRoot();
        var imageDirectory = Path.Combine(repositoryRoot, "src", "Ccw.Sports.BoxingTrainer.Maui", "Resources", "Images");
        var mauiProject = Path.Combine(repositoryRoot, "src", "Ccw.Sports.BoxingTrainer.Maui", "Ccw.Sports.BoxingTrainer.Maui.csproj");
        var evaluated = EvaluateAndroidImageItems(mauiProject);

        Assert.That(pool, Is.EquivalentTo(new[]
        {
            "goal_technique.jpg", "goal_high_intensity.jpg", "goal_oxygen.jpg", "goal_coordination.jpg",
            "goal_young_athlete.png", "goal_veteran_athlete.png", "goal_black_athlete.png", "goal_white_athlete.png",
        }));
        Assert.That(selected.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(5));
        Assert.That(pool.Where(image => image.EndsWith(".png", StringComparison.Ordinal))
            .Select(image => Path.Combine(imageDirectory, image)).All(File.Exists), Is.True);
        Assert.That(evaluated.MauiImages, Does.Contain("Resources/Images/goal_black_athlete.png"));
        Assert.That(evaluated.MauiImages, Does.Contain("Resources/Images/goal_veteran_athlete.png"));
        Assert.That(evaluated.MauiImages, Does.Contain("Resources/Images/goal_white_athlete.png"));
        Assert.That(evaluated.MauiImages, Does.Contain("Resources/Images/goal_young_athlete.png"));
        Assert.That(pool.Where(image => image.EndsWith(".jpg", StringComparison.Ordinal))
            .Select(image => "Platforms/Android/Resources/drawable/" + Path.GetFileNameWithoutExtension(image) + ".webp")
            .All(evaluated.AndroidResources.Contains), Is.True);
    }

    private static (string[] MauiImages, string[] AndroidResources) EvaluateAndroidImageItems(string projectPath)
    {
        using var process = Process.Start(new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "msbuild", projectPath, "-getItem:MauiImage,AndroidResource", "-p:TargetFramework=net10.0-android", "-p:CcwEnvironment=Dev", "-nologo" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("Could not start MSBuild to inspect Android image items.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"MSBuild image item evaluation failed: {error}");
        }

        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items");
        return (
            items.GetProperty("MauiImage").EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray(),
            items.GetProperty("AndroidResource").EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray());
    }

    private static string NormalizeIdentity(string identity) => identity.Replace('\\', '/');

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AGENTS.architecture.md")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the BoxingTrainer repository root.");
    }
}
