using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

[TestFixture]
public sealed class UserDataModelTests
{
    [Test]
    public void Preferences_NormalizeIds_TrimDistinctSorted()
    {
        var prefs = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, [" gloves ", "bag", "gloves"], ["b", "a"]);

        Assert.That(prefs.Equipment, Is.EqualTo(new[] { "bag", "gloves" }));
        Assert.That(prefs.ExcludedTechniqueIds, Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public void Preferences_EqualRegardlessOfInputOrder()
    {
        var a = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, ["x", "y"]);
        var b = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, ["y", "x"]);

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void Preferences_Default_IsBoxingHeavyBagWithoutExtras()
    {
        Assert.That(UserPreferences.Default.Sports, Is.EqualTo(new[] { CombatSport.Boxing }));
        Assert.That(UserPreferences.Default.TrainingMode, Is.EqualTo(TrainingMode.HeavyBag));
        Assert.That(UserPreferences.Default.Equipment, Is.Empty);
        Assert.That(UserPreferences.Default.ExcludedTechniqueIds, Is.Empty);
    }

    [Test]
    public void Preferences_Invalid_Throws()
    {
        Assert.Throws<DomainValidationException>(() => new UserPreferences([(CombatSport)99], TrainingMode.HeavyBag));
        Assert.Throws<DomainValidationException>(() => new UserPreferences([CombatSport.Boxing], (TrainingMode)0));
        Assert.Throws<DomainValidationException>(() => new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, [" "]));
        Assert.Throws<DomainValidationException>(() => new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, null, [null!]));
    }

    [Test]
    public void Preferences_Sports_AreDistinctAndInSportOrder()
    {
        var prefs = new UserPreferences([CombatSport.MuayThai, CombatSport.Boxing, CombatSport.Boxing], TrainingMode.HeavyBag);

        Assert.That(prefs.Sports, Is.EqualTo(new[] { CombatSport.Boxing, CombatSport.MuayThai }));
        Assert.That(prefs, Is.EqualTo(new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag)));
    }

    [Test]
    public void Preferences_WithoutASport_Throws()
    {
        Assert.Throws<DomainValidationException>(() => new UserPreferences([], TrainingMode.HeavyBag));
    }

    [Test]
    public void Preferences_TemplateSport_FallsBackToTheFirstChosenSport()
    {
        var picked = new UserPreferences([CombatSport.Boxing, CombatSport.MuayThai], TrainingMode.HeavyBag, templateSport: CombatSport.MuayThai);

        Assert.That(picked.TemplateSport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(picked.WithSports([CombatSport.Boxing, CombatSport.Kickboxing]).TemplateSport, Is.EqualTo(CombatSport.Boxing));
        Assert.That(picked.WithOptionalBlocks(false, false).TemplateSport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(picked.WithTemplateSport(CombatSport.Boxing).TemplateSport, Is.EqualTo(CombatSport.Boxing));
    }

    [Test]
    public void PaceAdjustment_Bounds()
    {
        Assert.DoesNotThrow(() => new PaceAdjustment(TimeSpan.Zero, PaceAdjustment.MinPacePercent));
        Assert.DoesNotThrow(() => new PaceAdjustment(TimeSpan.FromSeconds(1), PaceAdjustment.MaxPacePercent));
        Assert.Throws<DomainValidationException>(() => new PaceAdjustment(TimeSpan.FromSeconds(-1), 100));
        Assert.Throws<DomainValidationException>(() => new PaceAdjustment(TimeSpan.Zero, 24));
        Assert.Throws<DomainValidationException>(() => new PaceAdjustment(TimeSpan.Zero, 401));
    }

    [Test]
    public void HistoryEntry_NormalizesTimestampToUtcMilliseconds()
    {
        var local = new DateTimeOffset(2026, 11, 11, 14, 0, 0, 123, TimeSpan.FromHours(2)).AddTicks(4567);
        var entry = new WorkoutHistoryEntry("h", local, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(5), WorkoutCompletionStatus.Completed);

        Assert.That(entry.CompletedAt.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(entry.CompletedAt, Is.EqualTo(new DateTimeOffset(2026, 11, 11, 12, 0, 0, 123, TimeSpan.Zero)));
    }

    [Test]
    public void HistoryEntry_TrimsWorkoutPlanId()
    {
        var entry = new WorkoutHistoryEntry("h", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(5), WorkoutCompletionStatus.Completed, null, "  w1 ");

        Assert.That(entry.WorkoutPlanId, Is.EqualTo("w1"));
    }

    [Test]
    public void HistoryEntry_ValueEquality_IncludesPaceAdjustments()
    {
        Assert.That(UserDataFixtures.History(), Is.EqualTo(UserDataFixtures.History()));
        var other = new WorkoutHistoryEntry("h1", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(21), WorkoutCompletionStatus.Completed, null, "w1");
        Assert.That(other, Is.Not.EqualTo(UserDataFixtures.History()));
    }

    [Test]
    public void HistoryEntry_Invalid_Throws()
    {
        var noon = UserDataFixtures.Noon;
        Assert.Throws<DomainValidationException>(() => new WorkoutHistoryEntry(" ", noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed));
        Assert.Throws<DomainValidationException>(() => new WorkoutHistoryEntry("h", noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.Zero, WorkoutCompletionStatus.Completed));
        Assert.Throws<DomainValidationException>(() => new WorkoutHistoryEntry("h", noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(1), (WorkoutCompletionStatus)7));
        Assert.Throws<DomainValidationException>(() => new WorkoutHistoryEntry("h", noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed, null, " "));
        Assert.Throws<DomainValidationException>(() => new WorkoutHistoryEntry("h", noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed, [null!]));
    }

    [Test]
    public void HistoryEntry_PaceAdjustments_MustBeChronologicalAndWithinDuration()
    {
        WorkoutHistoryEntry Build(params PaceAdjustment[] adjustments) =>
            new("h", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Power, TimeSpan.FromMinutes(5), WorkoutCompletionStatus.Completed, adjustments);

        Assert.DoesNotThrow(() => Build(new PaceAdjustment(TimeSpan.Zero, 90), new PaceAdjustment(TimeSpan.FromMinutes(2), 100), new PaceAdjustment(TimeSpan.FromMinutes(2), 110), new PaceAdjustment(TimeSpan.FromMinutes(5), 100)));
        Assert.Throws<DomainValidationException>(() => Build(new PaceAdjustment(TimeSpan.FromMinutes(5) + TimeSpan.FromMilliseconds(1), 100)));
        Assert.Throws<DomainValidationException>(() => Build(new PaceAdjustment(TimeSpan.FromMinutes(3), 100), new PaceAdjustment(TimeSpan.FromMinutes(2), 90)));
    }

    [Test]
    public void Favorite_KeepsTheExactPlan()
    {
        var plan = WorkoutPlanFixtures.Workout();
        var favorite = new FavoriteWorkout("f", UserDataFixtures.Noon, plan, "  Mine ");

        Assert.That(favorite.Plan, Is.SameAs(plan));
        Assert.That(favorite.Name, Is.EqualTo("Mine"));
    }

    [Test]
    public void Favorite_Invalid_Throws()
    {
        var plan = WorkoutPlanFixtures.Workout();
        Assert.Throws<DomainValidationException>(() => new FavoriteWorkout(" ", UserDataFixtures.Noon, plan));
        Assert.Throws<DomainValidationException>(() => new FavoriteWorkout("f", UserDataFixtures.Noon, null!));
        Assert.Throws<DomainValidationException>(() => new FavoriteWorkout("f", UserDataFixtures.Noon, plan, " "));
    }
}
