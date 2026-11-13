using Ccw.Boxing.BoxingTrainer.Domain.Recommendations;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns workout domain values (objectives, recommendation reasons, plans) into the localized texts the screens show. It reads <see cref="AppResources"/> on
/// every call so the texts follow the language chosen at runtime, and keeps that lookup out of the view models, which only assign the results.
/// </summary>
public sealed class WorkoutTexts
{
    /// <summary>The localized name of a training objective.</summary>
    public string ObjectiveName(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique => AppResources.ObjectiveTechnique,
        WorkoutObjective.Coordination => AppResources.ObjectiveCoordination,
        WorkoutObjective.SpeedAndExplosiveness => AppResources.ObjectiveSpeed,
        WorkoutObjective.Power => AppResources.ObjectivePower,
        WorkoutObjective.AerobicConditioning => AppResources.ObjectiveAerobic,
        WorkoutObjective.HighIntensityConditioning => AppResources.ObjectiveHighIntensity,
        WorkoutObjective.FightOriented => AppResources.ObjectiveFight,
        WorkoutObjective.MixedConditioning => AppResources.ObjectiveMixed,
        _ => throw new ArgumentOutOfRangeException(nameof(objective), objective, "Unknown objective."),
    };

    /// <summary>The localized one-line explanation of why a workout is recommended.</summary>
    public string ReasonText(RecommendationReason reason) => reason switch
    {
        RecommendationReason.FirstSession => AppResources.ReasonFirstSession,
        RecommendationReason.NotTrainedYet => AppResources.ReasonNotTrainedYet,
        RecommendationReason.LongestSinceTrained => AppResources.ReasonLongestSinceTrained,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown reason."),
    };

    /// <summary>The localized summary line of a plan, for example "4 rounds · 15 min".</summary>
    public string Summary(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return string.Format(AppResources.Culture ?? System.Globalization.CultureInfo.CurrentUICulture, AppResources.WorkoutSummaryFormat, plan.Rounds.Length, PureWorkoutSummary.Minutes(plan));
    }

    /// <summary>A card entry titled by the plan's objective.</summary>
    public WorkoutCard CreateCard(WorkoutPlan plan) => new(ObjectiveName(plan.Objective), Summary(plan), plan);
}
