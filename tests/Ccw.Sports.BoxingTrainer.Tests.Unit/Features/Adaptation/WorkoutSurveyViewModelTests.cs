using System.Globalization;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

/// <summary>The post-workout survey: the two slider questions, that both start in the middle, that the single button stores the defaults and that the answers reach the adaptation profile.</summary>
[TestFixture]
public sealed class WorkoutSurveyViewModelTests
{
    private InMemoryTrainingProfilePort _store = null!;
    private InMemoryWorkoutHistoryPort _history = null!;
    private FeedbackAdaptationService _adaptation = null!;
    private IAppNavigationService _navigation = null!;
    private WorkoutSurveyViewModel _sut = null!;

    [SetUp]
    public async Task SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _store = new InMemoryTrainingProfilePort();
        _history = new InMemoryWorkoutHistoryPort();
        await _history.AppendAsync(UserDataFixtures.History("h1"));
        _adaptation = new FeedbackAdaptationService(_store, _history);
        _navigation = Substitute.For<IAppNavigationService>();
        _sut = new WorkoutSurveyViewModel(_adaptation, _navigation, Substitute.For<IAppLogger>());
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private async Task OpenForAsync(string id)
    {
        ((IQueryAttributable)_sut).ApplyQueryAttributes(new Dictionary<string, object> { [WorkoutSurveyViewModel.EntryIdQueryKey] = id });
        await _sut.LoadCommand.ExecuteAsync(null);
    }

    [Test]
    public void Questions_OfferThreeAnswersEach()
    {
        Assert.That(_sut.Pacing.Choices.Select(c => c.Label), Is.EqualTo(new[] { "Too slow", "Just right", "Too fast" }));
        Assert.That(_sut.Difficulty.Choices.Select(c => c.Label), Is.EqualTo(new[] { "Too simple", "Just right", "Too complex" }));
        Assert.That(_sut.Questions, Is.EqualTo(new[] { _sut.Pacing, _sut.Difficulty }));
    }

    [Test]
    public void BothSlidersStartInTheMiddle()
    {
        Assert.That(_sut.Pacing.SelectedValue, Is.EqualTo((int)PacingFeedback.Right));
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.Right));
        Assert.That(_sut.Questions.Select(q => q.SliderPosition), Is.All.EqualTo(1));
    }

    [Test]
    public async Task Submit_NeedsOnlyASession()
    {
        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.False, "no session yet");
        await OpenForAsync("h1");

        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.True, "the defaults can be confirmed as they are");
    }

    [Test]
    public void SelectingAnAnswer_DeselectsTheOthersAndMovesTheSlider()
    {
        _sut.Pacing.Choices[0].SelectCommand.Execute(null);

        Assert.That(_sut.Pacing.Choices.Select(c => c.IsSelected), Is.EqualTo(new[] { true, false, false }));
        Assert.That(_sut.Pacing.SelectedValue, Is.EqualTo((int)PacingFeedback.TooSlow));
        Assert.That(_sut.Pacing.SliderPosition, Is.EqualTo(0));
    }

    [Test]
    public void DraggingTheSlider_SelectsTheNearestAnswerLiveWithoutMovingTheThumb()
    {
        _sut.Difficulty.SliderPosition = 1.1;
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.Right));
        Assert.That(_sut.Difficulty.SliderPosition, Is.EqualTo(1.1), "a slow drag must be able to cross the halfway point");

        _sut.Difficulty.SliderPosition = 1.4;
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.Right));

        _sut.Difficulty.SliderPosition = 1.6;
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.TooComplex));
        Assert.That(_sut.Difficulty.SliderPosition, Is.EqualTo(1.6));
    }

    [Test]
    public void ReleasingTheThumb_SnapsItOntoTheSelectedAnswer()
    {
        _sut.Difficulty.SliderPosition = 1.8;

        _sut.Difficulty.SnapCommand.Execute(null);

        Assert.That(_sut.Difficulty.SliderPosition, Is.EqualTo(2));
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.TooComplex));
    }

    [Test]
    public async Task Submit_WithTheDefaults_StoresTheAnswersAndLeaves()
    {
        await OpenForAsync("h1");

        await _sut.SubmitCommand.ExecuteAsync(null);

        var profile = await _adaptation.Handle(new GetAdaptationProfileQuery());
        Assert.That(profile.AppliedFeedbackEntryIds, Is.EqualTo(new[] { "h1" }));
        await _navigation.Received(1).NavigateBackAsync();
    }

    [Test]
    public async Task Submit_AppliesTheAnswersToTheAdaptationProfile()
    {
        await OpenForAsync("h1");
        _sut.Pacing.Choices[0].SelectCommand.Execute(null);

        await _sut.SubmitCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.False);
        var profile = await _adaptation.Handle(new GetAdaptationProfileQuery());
        Assert.That(profile.PacePercent, Is.EqualTo(120), "'too slow' makes the next workout a tenth faster than the 1.1× the session finished with");
    }

    [Test]
    public async Task TheTextUnderTheButton_FollowsTheSelectedAnswers()
    {
        await OpenForAsync("h1");
        Assert.That(_sut.NextWorkoutText, Is.EqualTo(AppResources.SurveyNextSame));

        _sut.Pacing.Choices[0].SelectCommand.Execute(null);
        Assert.That(_sut.NextWorkoutText, Is.EqualTo(AppResources.SurveyNextHarder));

        _sut.Difficulty.Choices[2].SelectCommand.Execute(null);
        Assert.That(_sut.NextWorkoutText, Is.EqualTo(AppResources.SurveyNextFasterSimpler));

        _sut.Pacing.SliderPosition = 2;
        Assert.That(_sut.NextWorkoutText, Is.EqualTo(AppResources.SurveyNextEasier));
    }

    [Test]
    public async Task TheTextUnderTheButton_DoesNotPromiseAChangeASettingCannotMake()
    {
        _store.Stored = new AdaptationProfile(100, 1);
        await OpenForAsync("h1");

        _sut.Difficulty.Choices[0].SelectCommand.Execute(null);

        Assert.That(_sut.NextWorkoutText, Is.EqualTo(AppResources.SurveyNextSame));
    }

    [Test]
    public async Task Submit_ForAnUnknownSession_ShowsTheFailureAndAllowsARetry()
    {
        await OpenForAsync("unknown");
        _sut.Pacing.Choices[2].SelectCommand.Execute(null);

        await _sut.SubmitCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.True);
        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task WithoutASessionIdInTheNavigationQuery_ThePageClosesItself()
    {
        await _sut.LoadCommand.ExecuteAsync(null);

        await _navigation.Received(1).NavigateBackAsync();
        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.False);
    }

    [Test]
    public async Task AnEscapedSessionIdInTheNavigationQuery_IsUnescapedBeforeItIsUsed()
    {
        var odd = "entry 1/a+b";
        await _history.AppendAsync(UserDataFixtures.History(odd));
        ((IQueryAttributable)_sut).ApplyQueryAttributes(new Dictionary<string, object> { [WorkoutSurveyViewModel.EntryIdQueryKey] = Uri.EscapeDataString(odd) });
        await _sut.LoadCommand.ExecuteAsync(null);
        _sut.Pacing.Choices[2].SelectCommand.Execute(null);

        await _sut.SubmitCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.False);
    }

    [Test]
    public async Task WithASessionIdInTheNavigationQuery_ThePageStaysOpen()
    {
        await OpenForAsync("h1");

        await _navigation.DidNotReceive().NavigateBackAsync();
    }
}
