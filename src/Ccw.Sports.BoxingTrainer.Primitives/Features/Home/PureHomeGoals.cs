using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>One goal card on the home screen: the training goal and the round structure its suggested workout uses.</summary>
/// <param name="Objective">The training goal the workout is planned for.</param>
/// <param name="Rounds">Number of rounds.</param>
/// <param name="RoundSeconds">Length of a round in seconds.</param>
/// <param name="RestSeconds">Rest between rounds in seconds.</param>
public sealed record HomeGoalSpec(WorkoutObjective Objective, int Rounds, int RoundSeconds, int RestSeconds);

/// <summary>
/// The fixed set of goal-based workouts the home screen offers next to the personal recommendation (technique, coordination, high-intensity and aerobic "oxygen" conditioning)
/// and their conversion into planner options for one sport on top of the user's own defaults (equipment, excluded techniques).
/// </summary>
public static class PureHomeGoals
{
    /// <summary>The goal cards in display order, each with the round structure that suits its goal.</summary>
    public static IReadOnlyList<HomeGoalSpec> Goals { get; } =
    [
        new(WorkoutObjective.Technique, 4, 180, 60),
        new(WorkoutObjective.Coordination, 4, 180, 60),
        new(WorkoutObjective.HighIntensityConditioning, 6, 120, 30),
        new(WorkoutObjective.AerobicConditioning, 3, 300, 60),
    ];

    /// <summary>
    /// Applies a goal's objective and round structure to the user's defaults for one sport, with only that sport's weapons, clamped into the ranges the planner accepts.
    /// </summary>
    public static CustomWorkoutOptions ToOptions(CustomWorkoutOptions defaults, HomeGoalSpec goal, CombatSport sport)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(goal);
        return PureCustomWorkoutRequest.Clamp(defaults with
        {
            Sport = sport,
            ChosenSports = [sport],
            SeedSport = null,
            Restrictions = [.. PureSportSelection.RestrictionsFor([sport])],
            Objective = goal.Objective,
            RoundCount = goal.Rounds,
            RoundDuration = TimeSpan.FromSeconds(goal.RoundSeconds),
            Rest = TimeSpan.FromSeconds(goal.RestSeconds),
        });
    }
}
