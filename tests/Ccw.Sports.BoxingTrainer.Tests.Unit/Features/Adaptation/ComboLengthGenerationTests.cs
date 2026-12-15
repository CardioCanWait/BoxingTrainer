using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

/// <summary>The combination length setting in the generator: called combinations get at most one punch longer or shorter, and every template still builds.</summary>
[TestFixture]
public sealed class ComboLengthGenerationTests
{
    private static int Longest(WorkoutPlan plan) =>
        plan.Rounds.SelectMany(r => r.Drills).Where(d => d.ExecutionMode == DrillExecutionMode.CalledCombination).Max(d => d.Techniques.Length);

    [Test]
    public void EveryTemplateBuildsWithEveryStep_AndTheLongestCombinationFollowsIt()
    {
        var planner = new WorkoutPlanner();
        foreach (var sport in Enum.GetValues<CombatSport>())
        {
            foreach (var template in PureWorkoutTemplateCatalog.All)
            {
                var preferences = new UserPreferences([sport], TrainingMode.HeavyBag);
                var request = PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(template, preferences), 7);
                var limit = template.Objective switch
                {
                    WorkoutObjective.HighIntensityIntervalTraining => 3,
                    WorkoutObjective.Technique => 8,
                    WorkoutObjective.SpeedAndPower or WorkoutObjective.AerobicConditioning => 4,
                    _ => throw new ArgumentOutOfRangeException(),
                };
                foreach (var step in new[] { -1, 0, 1 })
                {
                    var plan = planner.Plan(request.WithComboLengthStep(step));

                    Assert.That(Longest(plan), Is.LessThanOrEqualTo(limit), $"{sport} {template.Id} {step}");
                }
            }
        }
    }

    [Test]
    public void LongerCombinationsActuallyAppear()
    {
        var planner = new WorkoutPlanner();
        var preferences = UserPreferences.Default;
        var technique = PureWorkoutTemplateCatalog.All.Single(template => template.Objective == WorkoutObjective.Technique);
        int Total(int step) => Enumerable.Range(0, 100)
            .Sum(seed => Longest(planner.Plan(PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(technique, preferences), seed).WithComboLengthStep(step))));

        Assert.That(Total(-1), Is.LessThan(Total(0)));
        Assert.That(Total(1), Is.GreaterThan(Total(0)));
    }

    [TestCase(-2)]
    [TestCase(2)]
    public void AStepOfMoreThanOnePunchIsRejected(int step) =>
        Assert.Throws<DomainValidationException>(() =>
            PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(PureWorkoutTemplateCatalog.All[0], UserPreferences.Default), 1).WithComboLengthStep(step));
}
