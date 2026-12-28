using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NUnit.Framework;
using System.Diagnostics;
using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>
/// Checks that Home's real daily image pool holds distinct, registered images and that each target framework ships every one of them once:
/// Android as a same-named WebP drawable under <c>Platforms/Android/Resources</c>, the other targets as the JPEG <c>MauiImage</c>.
/// It evaluates the MAUI project with MSBuild, because the image items are conditional.
/// </summary>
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

        Assert.That(pool, Is.EquivalentTo(new[]
        {
            "home_goal_technique.jpg", "home_goal_high_intensity.jpg", "home_goal_oxygen.jpg", "home_goal_coordination.jpg",
            "home_athlete_young_black_male.jpg", "home_athlete_older_white_male.jpg", "home_athlete_black_female_long_guard.jpg", "home_athlete_white_female.jpg",
        }));
        Assert.That(selected.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(5));
        Assert.That(File.Exists(Path.Combine(imageDirectory, "home_athlete_black_female.jpg")), Is.False);
        Assert.That(pool.Select(image => Path.Combine(imageDirectory, image)).All(File.Exists), Is.True);
        var items = new[] { "net10.0", "net10.0-ios", "net10.0-android" }
            .ToDictionary(targetFramework => targetFramework, targetFramework => EvaluateImageItems(mauiProject, targetFramework));
        foreach (var (targetFramework, (images, androidResources)) in items)
        {
            var isAndroid = targetFramework == "net10.0-android";
            foreach (var image in pool)
            {
                Assert.That(images.Count(identity => identity == "Resources/Images/" + image), Is.EqualTo(isAndroid ? 0 : 1), $"{image} as MauiImage for {targetFramework}.");
                var drawable = "Platforms/Android/Resources/drawable/" + Path.ChangeExtension(image, ".webp");
                Assert.That(androidResources.Count(identity => identity == drawable), Is.EqualTo(isAndroid ? 1 : 0), $"{drawable} as AndroidResource for {targetFramework}.");
            }
        }
    }

    private static (string[] MauiImages, string[] AndroidResources) EvaluateImageItems(string projectPath, string targetFramework)
    {
        using var process = Process.Start(new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "msbuild", projectPath, "-getItem:MauiImage,AndroidResource", $"-p:TargetFramework={targetFramework}", "-p:CcwEnvironment=Dev", "-nologo" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("Could not start MSBuild to inspect image items.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"MSBuild image item evaluation failed for {targetFramework}: {error}");
        }

        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items");
        return (Identities(items, "MauiImage"), Identities(items, "AndroidResource"));
    }

    private static string[] Identities(JsonElement items, string itemType) =>
        items.GetProperty(itemType).EnumerateArray().Select(item => NormalizeIdentity(item.GetProperty("Identity").GetString()!)).ToArray();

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
