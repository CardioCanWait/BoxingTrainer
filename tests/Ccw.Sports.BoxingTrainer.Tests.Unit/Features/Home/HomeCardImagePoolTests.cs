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
        var evaluated = EvaluateMauiImageItems(mauiProject);

        Assert.That(pool, Is.EquivalentTo(new[]
        {
            "home_goal_technique.jpg", "home_goal_high_intensity.jpg", "home_goal_oxygen.jpg", "home_goal_coordination.jpg",
            "home_athlete_young_black_male.jpg", "home_athlete_older_white_male.jpg", "home_athlete_black_female_long_guard.jpg", "home_athlete_white_female.jpg",
        }));
        Assert.That(selected.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(5));
        Assert.That(File.Exists(Path.Combine(imageDirectory, "home_athlete_black_female.jpg")), Is.False);
        Assert.That(pool.Select(image => Path.Combine(imageDirectory, image)).All(File.Exists), Is.True);
        foreach (var targetFramework in new[] { "net10.0", "net10.0-ios", "net10.0-android" })
        {
            var images = EvaluateMauiImageItems(mauiProject, targetFramework);
            foreach (var image in pool)
            {
                Assert.That(images.Count(identity => identity == "Resources/Images/" + image), Is.EqualTo(1), $"{image} must be included exactly once for {targetFramework}.");
            }
        }

        var androidItems = EvaluateAndroidImageItems(mauiProject);
        Assert.That(pool.Where(image => image.StartsWith("home_goal_", StringComparison.Ordinal))
            .Select(image => "Platforms/Android/Resources/drawable/" + Path.GetFileNameWithoutExtension(image).Replace("home_goal_", "goal_", StringComparison.Ordinal) + ".webp")
            .All(androidItems.AndroidResources.Contains), Is.True, "Every Home jpg must have its Android WebP resource.");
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
            throw new InvalidOperationException($"MSBuild Android image item evaluation failed: {error}");
        }

        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items");
        return (
            items.GetProperty("MauiImage").EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray(),
            items.GetProperty("AndroidResource").EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray());
    }

    private static string[] EvaluateMauiImageItems(string projectPath, string targetFramework = "net10.0-android")
    {
        using var process = Process.Start(new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "msbuild", projectPath, "-getItem:MauiImage", $"-p:TargetFramework={targetFramework}", "-p:CcwEnvironment=Dev", "-nologo" },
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
        return items.GetProperty("MauiImage").EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray();
    }

    private static string NormalizeIdentity(string identity) => identity.Replace('\\', '/');

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Ccw.Sports.BoxingTrainer.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the BoxingTrainer repository root.");
    }
}
