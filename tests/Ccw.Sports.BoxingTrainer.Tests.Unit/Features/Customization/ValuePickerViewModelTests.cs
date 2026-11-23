using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>The timer-style picker sheet: where the wheels start, what OK returns and what cancelling returns.</summary>
[TestFixture]
public sealed class ValuePickerViewModelTests
{
    private static WheelPickerSpec RoundLength => PureWheelPicker.ForDuration(PureCustomWorkoutRequest.MinRoundSeconds, PureCustomWorkoutRequest.MaxRoundSeconds, PureCustomWorkoutRequest.RoundStepSeconds);

    [Test]
    public void Wheels_StartOnTheCurrentValue()
    {
        var viewModel = new ValuePickerViewModel("Round length", RoundLength, 150, new PopupCloser());

        Assert.That(viewModel.SelectedPrimary, Is.EqualTo(2));
        Assert.That(viewModel.SelectedSecondary, Is.EqualTo(30));
        Assert.That(viewModel.HasSecondary, Is.True);
    }

    [Test]
    public async Task Accept_ReturnsTheValueTheWheelsMake_AndClosesTheSheet()
    {
        var closed = 0;
        var closer = new PopupCloser();
        closer.Attach(() =>
        {
            closed++;
            return Task.CompletedTask;
        });
        var viewModel = new ValuePickerViewModel("Round length", RoundLength, 180, closer);

        viewModel.SelectedPrimary = 4;
        viewModel.SelectedSecondary = 20;
        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That(await viewModel.Result, Is.EqualTo(260));
        Assert.That(closed, Is.EqualTo(1));
    }

    [Test]
    public async Task Accept_OfACombinationBelowTheMinimum_FirstCorrectsTheWheelsAndKeepsTheSheetOpen()
    {
        var closed = 0;
        var closer = new PopupCloser();
        closer.Attach(() =>
        {
            closed++;
            return Task.CompletedTask;
        });
        var viewModel = new ValuePickerViewModel("Round length", RoundLength, 180, closer);

        viewModel.SelectedPrimary = 0;
        viewModel.SelectedSecondary = 10;
        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That((viewModel.SelectedPrimary, viewModel.SelectedSecondary), Is.EqualTo((0, 30)), "the wheels show the value that will be confirmed");
        Assert.That(closed, Is.Zero);
        Assert.That(viewModel.Result.IsCompleted, Is.False);

        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That(await viewModel.Result, Is.EqualTo(PureCustomWorkoutRequest.MinRoundSeconds));
        Assert.That(closed, Is.EqualTo(1));
    }

    [Test]
    public async Task Accept_OfACombinationAboveTheMaximum_IsCorrectedOnTheWheelsFirst()
    {
        var viewModel = new ValuePickerViewModel("Round length", RoundLength, 180, new PopupCloser());

        viewModel.SelectedPrimary = 10;
        viewModel.SelectedSecondary = 50;
        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That((viewModel.SelectedPrimary, viewModel.SelectedSecondary), Is.EqualTo((10, 0)));
        Assert.That(viewModel.Result.IsCompleted, Is.False);
    }

    [Test]
    public async Task Cancel_ReturnsNull_AndAnAnswerIsFinal()
    {
        var viewModel = new ValuePickerViewModel("Round length", RoundLength, 180, new PopupCloser());

        await viewModel.CancelCommand.ExecuteAsync(null);
        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That(await viewModel.Result, Is.Null);
    }

    [Test]
    public async Task ARoundsPicker_HasOneWheelAndReturnsTheChosenNumber()
    {
        var viewModel = new ValuePickerViewModel("Rounds", PureWheelPicker.ForCount(1, 12), 4, new PopupCloser());

        viewModel.SelectedPrimary = 9;
        await viewModel.AcceptCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasSecondary, Is.False);
        Assert.That(await viewModel.Result, Is.EqualTo(9));
    }
}
