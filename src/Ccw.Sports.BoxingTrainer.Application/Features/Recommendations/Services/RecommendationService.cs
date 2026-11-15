using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;

/// <summary>
/// The app's way of answering "what should I train next?": gathers the user's preferences, adaptation profile, training history and the offline curated
/// workouts through their feature services and hands them to <see cref="PureWorkoutRecommender"/>, which holds all the decision logic. Read-only and offline:
/// the curated workouts come from the local cache and never block on the network. Storage problems (<see cref="UserDataStoreException"/>) propagate.
/// </summary>
public sealed class RecommendationService(
    UserPreferencesService preferences,
    FeedbackAdaptationService adaptation,
    WorkoutHistoryService history,
    CuratedCatalogService curated)
{
    /// <summary>Returns the recommended workout for the user.</summary>
    /// <exception cref="UserDataStoreException">The preferences, profile or history cannot be read.</exception>
    public async Task<WorkoutRecommendation> Handle(GetRecommendedWorkoutQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var input = new RecommendationInput(
            await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false),
            await adaptation.Handle(new GetAdaptationProfileQuery(), ct).ConfigureAwait(false),
            await history.Handle(new GetWorkoutHistoryQuery(), ct).ConfigureAwait(false),
            await curated.Handle(new GetCuratedWorkoutsQuery(), ct).ConfigureAwait(false));
        return PureWorkoutRecommender.Recommend(input);
    }
}
