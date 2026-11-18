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

/// <summary>The post-workout survey: the three questions, what is pre-selected, when Submit is possible and that the answers reach the adaptation profile.</summary>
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
    public void Questions_OfferTenExertionLevelsAndThreeAnswersEach()
    {
        Assert.That(_sut.Exertion.Choices.Select(c => c.Label), Is.EqualTo(Enumerable.Range(1, 10).Select(n => n.ToString(CultureInfo.InvariantCulture))));
        Assert.That(_sut.Pacing.Choices.Select(c => c.Label), Is.EqualTo(new[] { "Too slow", "Just right", "Too fast" }));
        Assert.That(_sut.Difficulty.Choices.Select(c => c.Label), Is.EqualTo(new[] { "Too simple", "Just right", "Too complex" }));
    }

    [Test]
    public void PaceAndDifficultyStartOnJustRight_ExertionStartsUnanswered()
    {
        Assert.That(_sut.Pacing.SelectedValue, Is.EqualTo((int)PacingFeedback.Right));
        Assert.That(_sut.Difficulty.SelectedValue, Is.EqualTo((int)DifficultyFeedback.Right));
        Assert.That(_sut.Exertion.SelectedValue, Is.Null);
    }

    [Test]
    public async Task Submit_NeedsAnExertionAnswerAndASession()
    {
        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.False, "no session yet");
        await OpenForAsync("h1");
        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.False, "no exertion yet");

        _sut.Exertion.Choices[6].SelectCommand.Execute(null);

        Assert.That(_sut.SubmitCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task SelectingAnAnswer_DeselectsTheOthers()
    {
        _sut.Pacing.Choices[0].SelectCommand.Execute(null);

        Assert.That(_sut.Pacing.Choices.Select(c => c.IsSelected), Is.EqualTo(new[] { true, false, false }));
        Assert.That(_sut.Pacing.SelectedValue, Is.EqualTo((int)PacingFeedback.TooSlow));
        await Task.CompletedTask;
    }

    [Test]
    public async Task Submit_AppliesTheAnswersToTheAdaptationProfile()
    {
        await OpenForAsync("h1");
        _sut.Exertion.Choices[1].SelectCommand.Execute(null);
        _sut.Pacing.Choices[0].SelectCommand.Execute(null);

        await _sut.SubmitCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.False);
        var profile = await _adaptation.Handle(new GetAdaptationProfileQuery());
        Assert.That(profile.PacePercent, Is.EqualTo(105), "'too slow' raises the pace one step");
    }

    [Test]
    public async Task Submit_ForAnUnknownSession_ShowsTheFailureAndAllowsARetry()
    {
        await OpenForAsync("unknown");
        _sut.Exertion.Choices[4].SelectCommand.Execute(null);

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
        _sut.Exertion.Choices[4].SelectCommand.Execute(null);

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
