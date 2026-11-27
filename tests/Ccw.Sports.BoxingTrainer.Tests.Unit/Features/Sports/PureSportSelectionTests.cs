using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Sports;

[TestFixture]
public sealed class PureSportSelectionTests
{
    private static readonly RestrictableCategory[] AllWeapons = [RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows];

    [Test]
    public void Turn_GoesRoundTheChosenSports()
    {
        CombatSport[] sports = [CombatSport.Boxing, CombatSport.MuayThai];

        Assert.That(Enumerable.Range(0, 5).Select(i => PureSportSelection.Turn(sports, i)),
            Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.MuayThai, CombatSport.Boxing, CombatSport.MuayThai, CombatSport.Boxing }));
    }

    [Test]
    public void Toggle_AddsAndRemovesInSportOrder()
    {
        var both = PureSportSelection.Toggle([CombatSport.MuayThai], CombatSport.Boxing, include: true);

        Assert.That(both, Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.MuayThai }));
        Assert.That(PureSportSelection.Toggle(both, CombatSport.MuayThai, include: false), Is.EqualTo(new[] { CombatSport.Boxing }));
    }

    [Test]
    public void Toggle_NeverEmptiesTheSelection()
    {
        Assert.That(PureSportSelection.Toggle([CombatSport.Kickboxing], CombatSport.Kickboxing, include: false), Is.EqualTo(new[] { CombatSport.Kickboxing }));
    }

    [Test]
    public void RestrictionsFor_SwitchesOffTheWeaponsNoChosenSportAllows()
    {
        Assert.That(PureSportSelection.RestrictionsFor([CombatSport.Boxing]), Is.EqualTo(AllWeapons));
        Assert.That(PureSportSelection.RestrictionsFor([CombatSport.Kickboxing]), Is.EqualTo(new[] { RestrictableCategory.Elbows }));
        Assert.That(PureSportSelection.RestrictionsFor([CombatSport.Boxing, CombatSport.MuayThai]), Is.Empty);
    }

    [TestCase(new[] { CombatSport.Boxing }, new[] { RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows }, CombatSport.Boxing)]
    [TestCase(new[] { CombatSport.Boxing }, new[] { RestrictableCategory.Knees, RestrictableCategory.Elbows }, CombatSport.Kickboxing)]
    [TestCase(new[] { CombatSport.Boxing }, new RestrictableCategory[0], CombatSport.MuayThai)]
    [TestCase(new[] { CombatSport.MuayThai }, new[] { RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows }, CombatSport.MuayThai)]
    [TestCase(new[] { CombatSport.Boxing, CombatSport.MuayThai }, new[] { RestrictableCategory.Elbows }, CombatSport.MuayThai)]
    [TestCase(new[] { CombatSport.Boxing, CombatSport.Kickboxing }, new[] { RestrictableCategory.Elbows }, CombatSport.Kickboxing)]
    public void SportFor_PrefersTheNarrowestChosenSportThatAllowsTheWeapons(CombatSport[] chosen, RestrictableCategory[] switchedOff, CombatSport expected)
    {
        Assert.That(PureSportSelection.SportFor(chosen, switchedOff), Is.EqualTo(expected));
    }

    [Test]
    public void SportFor_IgnoresDefence_WhichEverySportAllows()
    {
        Assert.That(PureSportSelection.SportFor([CombatSport.Boxing], [.. AllWeapons, RestrictableCategory.Defense]), Is.EqualTo(CombatSport.Boxing));
    }
}
