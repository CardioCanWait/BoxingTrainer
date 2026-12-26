using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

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

    private static SubmitWorkoutFeedbackCommand Submit(string id, PacingFeedback pacing = PacingFeedback.TooSlow, DifficultyFeedback difficulty = DifficultyFeedback.TooSimple) =>
        new(new WorkoutFeedback(id, pacing, difficulty));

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

        Assert.That((outcome.Profile.PacePercent, outcome.Profile.ComboLengthStep), Is.EqualTo((120, 1)), "the recorded session finished at 1.1×");
        Assert.That(_store.Stored, Is.EqualTo(outcome.Profile));
    }

    [Test]
    public async Task Submit_StartsFromThePaceTheSessionFinishedWith()
    {
        await _history.AppendAsync(new WorkoutHistoryEntry("h1", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Technique, TimeSpan.FromMinutes(20),
            WorkoutCompletionStatus.Completed, [new PaceAdjustment(TimeSpan.FromMinutes(1), 140)], finalPacePercent: 140));

        var outcome = await _service.Handle(Submit("h1", PacingFeedback.TooFast));

        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(130));
    }

    [Test]
    public async Task Submit_ForASessionRecordedWithoutAFinishingPace_UsesItsLastPaceChange()
    {
        await _history.AppendAsync(new WorkoutHistoryEntry("h1", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Technique, TimeSpan.FromMinutes(20),
            WorkoutCompletionStatus.Completed, [new PaceAdjustment(TimeSpan.FromMinutes(1), 120), new PaceAdjustment(TimeSpan.FromMinutes(2), 60)]));

        var outcome = await _service.Handle(Submit("h1", PacingFeedback.Right));

        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(60));
    }

    [Test]
    public async Task Submit_SameSessionTwice_ChangesNothingTheSecondTimeAndDoesNotSaveAgain()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1"));
        await _service.Handle(Submit("h1"));

        var second = await _service.Handle(Submit("h1"));

        Assert.That(second.PaceChange, Is.EqualTo(0));
        Assert.That(_store.Stored!.AppliedFeedbackEntryIds, Has.Length.EqualTo(1));
        Assert.That(_store.SaveCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task Submit_SuccessiveSessions_EachStartFromTheirOwnFinishingPace()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1", UserDataFixtures.Noon.AddDays(-1)));
        await _history.AppendAsync(new WorkoutHistoryEntry("h2", UserDataFixtures.Noon, CombatSport.Boxing, WorkoutObjective.Technique, TimeSpan.FromMinutes(20),
            WorkoutCompletionStatus.Completed, [], finalPacePercent: 120));

        await _service.Handle(Submit("h1"));
        await _service.Handle(Submit("h2"));

        Assert.That(_store.Stored!.PacePercent, Is.EqualTo(130), "each answer starts from what that session finished with");
        Assert.That(_store.Stored.AppliedFeedbackEntryIds, Has.Length.EqualTo(2));
    }

    [Test]
    public void NullArguments_AreRejectedBeforeAnyWork()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _service.Handle((SubmitWorkoutFeedbackCommand)null!));
        Assert.ThrowsAsync<ArgumentException>(() => _service.Handle(new SubmitWorkoutFeedbackCommand(null!)));
        Assert.ThrowsAsync<ArgumentNullException>(() => _service.Handle((GetAdaptationProfileQuery)null!));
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

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => _service.Handle(Submit($"h{i}", PacingFeedback.Right, DifficultyFeedback.Right))));

        Assert.That(_store.Stored!.AppliedFeedbackEntryIds, Has.Length.EqualTo(20));
    }

    [Test]
    public async Task Submit_ReplayAfterManyNewerSessions_IsEitherRejectedOrIgnored_NeverAppliedTwice()
    {
        const int total = AdaptationProfile.MaxRememberedFeedbackEntries + 10;
        for (var i = 0; i < total; i++)
        {
            await _history.AppendAsync(UserDataFixtures.History($"h{i}", UserDataFixtures.Noon.AddMinutes(i)));
        }

        for (var i = 0; i < total; i++)
        {
            try
            {
                await _service.Handle(Submit($"h{i}"));
            }
            catch (DomainValidationException)
            {
                // too old to attach feedback: acceptable, nothing is applied
            }
        }

        var afterFirstPass = _store.Stored!;
        var savesAfterFirstPass = _store.SaveCalls;
        for (var i = 0; i < total; i++)
        {
            try
            {
                await _service.Handle(Submit($"h{i}"));
            }
            catch (DomainValidationException)
            {
            }
        }

        Assert.That(_store.Stored, Is.EqualTo(afterFirstPass));
        Assert.That(_store.SaveCalls, Is.EqualTo(savesAfterFirstPass));
        Assert.That(savesAfterFirstPass, Is.EqualTo(AdaptationProfile.MaxRememberedFeedbackEntries));
    }

    [Test]
    public async Task Submit_SessionOlderThanTheNewestFifty_IsRejected()
    {
        for (var i = 0; i < AdaptationProfile.MaxRememberedFeedbackEntries + 1; i++)
        {
            await _history.AppendAsync(UserDataFixtures.History($"h{i}", UserDataFixtures.Noon.AddMinutes(i)));
        }

        Assert.ThrowsAsync<DomainValidationException>(() => _service.Handle(Submit("h0")));
        Assert.That(_store.Stored, Is.Null);
    }

    [Test]
    public async Task StorageFailure_PropagatesToCaller()
    {
        await _history.AppendAsync(UserDataFixtures.History("h1"));
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "disk full");

        Assert.ThrowsAsync<UserDataStoreException>(() => _service.Handle(Submit("h1")));
    }

    [Test]
    public async Task GetProfile_UnreadableProfile_FallsBackToStarterSoWorkoutsCanStillBeBuilt()
    {
        _store.Failure = new UserDataStoreException(UserDataStoreError.Malformed, "broken");

        Assert.That(await _service.Handle(new GetAdaptationProfileQuery()), Is.EqualTo(AdaptationProfile.Starter));
    }

    [Test]
    public async Task SetStartingPace_PreservesOtherAdaptationPreferences()
    {
        _store.Stored = new AdaptationProfile(80, 1, ["h1", "h2"]);

        await _service.Handle(new SetStartingPaceCommand(120));

        Assert.That(_store.Stored, Is.EqualTo(new AdaptationProfile(120, 1, ["h1", "h2"])));
    }
}
