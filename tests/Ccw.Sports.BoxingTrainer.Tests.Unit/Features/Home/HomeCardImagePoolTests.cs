using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using NUnit.Framework;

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

        Assert.That(pool, Is.EquivalentTo(new[]
        {
            "goal_technique.jpg", "goal_high_intensity.jpg", "goal_oxygen.jpg", "goal_coordination.jpg",
            "goal_young_athlete.png", "goal_veteran_athlete.png", "goal_black_athlete.png", "goal_white_athlete.png",
        }));
        Assert.That(selected.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(5));
        Assert.That(pool.Where(image => image.EndsWith(".png", StringComparison.Ordinal))
            .Select(image => Path.Combine(imageDirectory, image)).All(File.Exists), Is.True);
    }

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
