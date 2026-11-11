using Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.UserData;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class FeedbackAdaptationServiceTests
{
    private InMemoryTrainingProfilePort _store = null!;
    private InMemoryWorkoutHistoryPort _history = null!;
    private FeedbackAdaptationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryTrainingProfilePort();
        _history = new InMemoryWorkoutHistoryPort();
        _service = new FeedbackAdaptationService(_store, _history);
    }

    private static SubmitWorkoutFeedbackCommand Submit(string id, int exertion = 2, PacingFeedback pacing = PacingFeedback.TooSlow, DifficultyFeedback difficulty = DifficultyFeedback.TooSimple) =>
        new(new WorkoutFeedback(id, exertion, pacing, difficulty));

    [Test]
    public async Task GetProfile_NothingStored_ReturnsStarter() =>
        Assert.That(await _service.Handle(new GetAdaptationProfileQuery()), Is.EqualTo(AdaptationProfile.Starter));

    [Test]
    public async Task GetProfile_ReturnsStoredProfile()
    {
        _store.Stored = AdaptationFixtures.Profile();

        Assert.That(await _service.Handle(new GetAdaptationProfileQuery()), Is.EqualTo(AdaptationFixtures.Profile()));
    }

    [Test]
    public async Task Submit_AppliesFeedbackToStarterAndStoresResult()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1"));

        var outcome = await _service.Handle(Submit("h1"));

        Assert.That(outcome.Profile.Intensity, Is.EqualTo(AdaptationProfile.Starter.Intensity + 0.5));
        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(105));
        Assert.That(_store.Stored, Is.EqualTo(outcome.Profile));
    }

    [Test]
    public async Task Submit_EndedEarlySession_DoesNotRaiseDials()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1", status: WorkoutCompletionStatus.EndedEarly));

        var outcome = await _service.Handle(Submit("h1"));

        Assert.That(outcome.Profile.Intensity, Is.EqualTo(AdaptationProfile.Starter.Intensity));
        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(100));
    }

    [Test]
    public async Task Submit_SameSessionTwice_ChangesNothingTheSecondTimeAndDoesNotSaveAgain()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1"));
        await _service.Handle(Submit("h1"));

        var second = await _service.Handle(Submit("h1"));

        Assert.That(second.IntensityChange, Is.EqualTo(0));
        Assert.That(_store.Stored!.FeedbackCount, Is.EqualTo(1));
        Assert.That(_store.SaveCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task Submit_SuccessiveSessions_AccumulateGradually()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1", UserDataFixtures.Noon.AddDays(-1)));
        await _history.AppendAsync(UserDataFixtures.History("h2", UserDataFixtures.Noon));

        await _service.Handle(Submit("h1"));
        await _service.Handle(Submit("h2"));

        Assert.That(_store.Stored!.Intensity, Is.EqualTo(AdaptationProfile.Starter.Intensity + 1.0));
        Assert.That(_store.Stored.FeedbackCount, Is.EqualTo(2));
    }

    [Test]
    public async Task Submit_UnknownSession_ThrowsAndStoresNothing()
    {
        Assert.ThrowsAsync<DomainValidationException>(() => _service.Handle(Submit("missing")));

        Assert.That(_store.Stored, Is.Null);
    }

    [Test]
    public async Task Submit_ConcurrentSessions_LoseNoUpdate()
    {
        for (var i = 0; i < 20; i++)
        {
            await _history.AppendAsync(UserDataFixtures.History($"h{i}", UserDataFixtures.Noon.AddMinutes(i)));
        }

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => _service.Handle(Submit($"h{i}", 7, PacingFeedback.Right, DifficultyFeedback.Right))));

        Assert.That(_store.Stored!.FeedbackCount, Is.EqualTo(20));
    }

    [Test]
    public async Task StorageFailure_PropagatesToCaller()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1"));
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "disk full");

        Assert.ThrowsAsync<UserDataStoreException>(() => _service.Handle(Submit("h1")));
        Assert.ThrowsAsync<UserDataStoreException>(() => _service.Handle(new GetAdaptationProfileQuery()));
    }
}
