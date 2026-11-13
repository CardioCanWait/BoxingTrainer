using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Customization;

/// <summary>
/// The choices on the optional customization screen: sport and equipment mode (heavy bag or shadowboxing), objective, round count and length, rest between
/// rounds and the technique families to leave out. Immutable; <see cref="PureCustomWorkoutRequest"/> turns it into a planner request and
/// <c>CustomWorkoutService</c> offers sensible defaults taken from the user's preferences.
/// </summary>
/// <param name="Sport">Combat sport.</param>
/// <param name="TrainingMode">Equipment mode: heavy bag or shadowboxing.</param>
/// <param name="Objective">Training objective.</param>
/// <param name="Skill">Skill level.</param>
/// <param name="Intensity">Intensity from 1 to 10.</param>
/// <param name="RoundCount">Number of main rounds.</param>
/// <param name="RoundDuration">Length of one round.</param>
/// <param name="Rest">Rest between rounds.</param>
/// <param name="Restrictions">Technique families to leave out.</param>
/// <param name="ExcludedTechniqueIds">Individual techniques left out (carried over from the user's preferences).</param>
public sealed record CustomWorkoutOptions(
    CombatSport Sport,
    TrainingMode TrainingMode,
    WorkoutObjective Objective,
    SkillLevel Skill,
    int Intensity,
    int RoundCount,
    TimeSpan RoundDuration,
    TimeSpan Rest,
    ImmutableArray<RestrictableCategory> Restrictions,
    ImmutableArray<string> ExcludedTechniqueIds);
