using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>The goal cards offered on the home screen.</summary>
[TestFixture]
public sealed class PureHomeGoalsTests
{
    [Test]
    public void Goals_AreTechniqueCoordinationHighIntensityAndAerobic_InThatOrder() =>
        Assert.That(PureHomeGoals.Goals.Select(g => g.Objective), Is.EqualTo(new[]
        {
            WorkoutObjective.Technique,
            WorkoutObjective.Coordination,
            WorkoutObjective.HighIntensityConditioning,
            WorkoutObjective.AerobicConditioning,
        }));

    [Test]
    public void Goals_StayInsideTheRangesTheCustomizeScreenOffers()
    {
        foreach (var goal in PureHomeGoals.Goals)
        {
            Assert.That(goal.Rounds, Is.InRange(PureCustomWorkoutRequest.MinRounds, PureCustomWorkoutRequest.MaxRounds), goal.Objective.ToString());
            Assert.That(goal.RoundSeconds, Is.InRange(PureCustomWorkoutRequest.MinRoundSeconds, PureCustomWorkoutRequest.MaxRoundSeconds), goal.Objective.ToString());
            Assert.That(goal.RestSeconds, Is.InRange(PureCustomWorkoutRequest.MinRestSeconds, PureCustomWorkoutRequest.MaxRestSeconds), goal.Objective.ToString());
            Assert.That(goal.RoundSeconds % PureCustomWorkoutRequest.RoundStepSeconds, Is.Zero, goal.Objective.ToString());
            Assert.That(goal.RestSeconds % PureCustomWorkoutRequest.RestStepSeconds, Is.Zero, goal.Objective.ToString());
        }
    }

    [Test]
    public void ToOptions_KeepsTheUsersSportEquipmentAndExclusionsAndAppliesTheGoal()
    {
        var defaults = PureCustomWorkoutRequest.Defaults([CombatSport.Kickboxing], TrainingMode.Shadowboxing, ["slip"]);
        var goal = PureHomeGoals.Goals[2];

        var options = PureHomeGoals.ToOptions(defaults, goal, CombatSport.Kickboxing);

        Assert.That(options.Sport, Is.EqualTo(CombatSport.Kickboxing));
        Assert.That(options.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(options.ExcludedTechniqueIds, Is.EqualTo(new[] { "slip" }));
        Assert.That(options.Objective, Is.EqualTo(WorkoutObjective.HighIntensityConditioning));
        Assert.That(options.RoundCount, Is.EqualTo(goal.Rounds));
        Assert.That(options.RoundDuration, Is.EqualTo(TimeSpan.FromSeconds(goal.RoundSeconds)));
        Assert.That(options.Rest, Is.EqualTo(TimeSpan.FromSeconds(goal.RestSeconds)));
    }
}
