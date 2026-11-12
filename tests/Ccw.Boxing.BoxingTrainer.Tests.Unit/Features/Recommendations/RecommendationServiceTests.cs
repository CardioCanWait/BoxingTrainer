using Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.History.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Recommendations.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Recommendations;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.UserData;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Recommendations;

/// <summary>The recommendation use case wired over in-memory ports: it must read preferences, profile and history and stay offline.</summary>
[TestFixture]
public sealed class RecommendationServiceTests
{
    private InMemoryUserPreferencesPort _preferences = null!;
    private InMemoryTrainingProfilePort _profile = null!;
    private InMemoryWorkoutHistoryPort _history = null!;
    private RecommendationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _preferences = new InMemoryUserPreferencesPort();
        _profile = new InMemoryTrainingProfilePort();
        _history = new InMemoryWorkoutHistoryPort();
        _service = new RecommendationService(
            new UserPreferencesService(_preferences),
            new FeedbackAdaptationService(_profile, _history),
            new WorkoutHistoryService(_history),
            new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache()));
    }

    [Test]
    public async Task Handle_NewUser_GetsTheStarterWorkoutForTheDefaultPreferences()
    {
        var result = await _service.Handle(new GetRecommendedWorkoutQuery());

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.Starter));
        Assert.That(result.Plan!.Sport, Is.EqualTo(UserPreferences.Default.Sport));
    }

    [Test]
    public async Task Handle_UsesStoredPreferencesProfileAndHistory()
    {
        _preferences.Stored = new UserPreferences(CombatSport.Kickboxing, TrainingMode.Shadowboxing);
        _profile.Stored = RecommendationFixtures.Advanced;
        await _history.AppendAsync(RecommendationFixtures.Entry("a", 1, WorkoutObjective.Technique));

        var result = await _service.Handle(new GetRecommendedWorkoutQuery());

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
        Assert.That(result.Spec.Sport, Is.EqualTo(CombatSport.Kickboxing));
        Assert.That(result.Spec.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(result.Spec.SkillLevel, Is.EqualTo(SkillLevel.Advanced));
        Assert.That(result.Spec.Objective, Is.Not.EqualTo(WorkoutObjective.Technique));
    }

    [Test]
    public void Handle_StorageFailure_Propagates()
    {
        _preferences.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "gone");

        Assert.ThrowsAsync<UserDataStoreException>(() => _service.Handle(new GetRecommendedWorkoutQuery()));
    }
}
