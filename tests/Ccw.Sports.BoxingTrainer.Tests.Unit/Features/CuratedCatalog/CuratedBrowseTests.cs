using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;

/// <summary>Curated workouts show the chosen sports first; the others stay one choice away.</summary>
[TestFixture]
public sealed class CuratedBrowseTests
{
    private static CuratedWorkout Curated(CombatSport sport) => new(
        new Domain.Planning.WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(PureCustomWorkoutRequest.Defaults([sport], TrainingMode.HeavyBag, []), 1)), 1);

    [Test]
    public void ShowsOnlyTheChosenSports_AndSaysThereAreOthers()
    {
        var browse = PureCuratedSportFilter.Browse([Curated(CombatSport.Boxing), Curated(CombatSport.MuayThai)], [CombatSport.Boxing], showAllSports: false);

        Assert.That(browse.Workouts.Select(w => w.Plan.Sport), Is.EqualTo(new[] { CombatSport.Boxing }));
        Assert.That(browse.HasOtherSports, Is.True);
    }

    [Test]
    public void ShowingAllSports_ListsEverythingInCatalogOrder()
    {
        var browse = PureCuratedSportFilter.Browse([Curated(CombatSport.MuayThai), Curated(CombatSport.Boxing)], [CombatSport.Boxing], showAllSports: true);

        Assert.That(browse.Workouts.Select(w => w.Plan.Sport), Is.EqualTo(new[] { CombatSport.MuayThai, CombatSport.Boxing }));
        Assert.That(browse.HasOtherSports, Is.True);
    }

    [Test]
    public void NothingHidden_SaysThereAreNoOthers()
    {
        var browse = PureCuratedSportFilter.Browse([Curated(CombatSport.Boxing)], [CombatSport.Boxing, CombatSport.Kickboxing], showAllSports: false);

        Assert.That(browse.HasOtherSports, Is.False);
    }
}
