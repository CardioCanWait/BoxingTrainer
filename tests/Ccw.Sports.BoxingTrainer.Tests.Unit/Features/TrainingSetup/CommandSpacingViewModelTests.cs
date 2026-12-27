using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Verifies that the Voice pause slider snaps, persists, reloads and restores its saved value after a failed write.</summary>
[TestFixture]
public sealed class CommandSpacingViewModelTests
{
    private static CommandSpacingViewModel Open(ISettings settings) => new(new CommandSpacingService(settings), Substitute.For<IAppLogger>());

    [Test]
    public void SliderValue_IsSnappedAndPersistsAcrossReload()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);

        sut.SliderPosition = 126;
        sut.LoadCommand.Execute(null);

        Assert.That(sut.PauseMilliseconds, Is.EqualTo(150));
        Assert.That(sut.PauseDescription, Does.Contain("150"));
    }

    [Test]
    public void Zero_IsSavedAndShownAsTheMinimum()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);
        sut.SliderPosition = 250;
        sut.SliderPosition = 0;

        Assert.That(Open(settings).PauseMilliseconds, Is.Zero);
    }

    [Test]
    public void FailedSave_RestoresThePreviouslySavedValue()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetInt(Arg.Any<string>(), Arg.Any<int>()).Returns(200);
        settings.When(s => s.SetInt(Arg.Any<string>(), Arg.Any<int>())).Do(_ => throw new InvalidOperationException("store down"));
        var sut = Open(settings);
        var changedProperties = new List<string?>();
        sut.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        sut.SliderPosition = 300;

        Assert.Multiple(() =>
        {
            Assert.That(sut.PauseMilliseconds, Is.EqualTo(200));
            Assert.That(sut.SliderPosition, Is.EqualTo(200));
            Assert.That(sut.HasSaveFailed, Is.True);
            Assert.That(changedProperties, Does.Contain(nameof(sut.SliderPosition)));
        });
    }

    [Test]
    public void Slider_DragMovesSmoothlyThenSnapsToSavedStepOnRelease()
    {
        var sut = Open(new InMemorySettings());

        sut.SliderPosition = 174;
        Assert.Multiple(() =>
        {
            Assert.That(sut.SliderPosition, Is.EqualTo(174));
            Assert.That(sut.PauseMilliseconds, Is.EqualTo(150));
        });

        sut.SnapCommand.Execute(null);

        Assert.That(sut.SliderPosition, Is.EqualTo(150));
    }

    [Test]
    public void SliderRange_MatchesThePurePreferenceRange()
    {
        var sut = Open(new InMemorySettings());

        Assert.Multiple(() =>
        {
            Assert.That(sut.MinimumMilliseconds, Is.EqualTo(PureCommandSpacing.MinimumMilliseconds));
            Assert.That(sut.MaximumMilliseconds, Is.EqualTo(PureCommandSpacing.MaximumMilliseconds));
        });

        sut.SetPace(200);

        Assert.Multiple(() =>
        {
            Assert.That(sut.MinimumMilliseconds, Is.Zero);
            Assert.That(sut.MaximumMilliseconds, Is.EqualTo(500));
            Assert.That(sut.SliderPosition, Is.InRange(sut.MinimumMilliseconds, sut.MaximumMilliseconds));
        });
    }

    [Test]
    public void SliderDescription_ShowsTheSavedEffectivePauseWhileDraggingPastTheLimit()
    {
        var sut = Open(new InMemorySettings());

        sut.SliderPosition = 5000;

        Assert.Multiple(() =>
        {
            Assert.That(sut.PauseMilliseconds, Is.EqualTo(PureCommandSpacing.MaximumMilliseconds));
            Assert.That(sut.PauseDescription, Does.Contain(PureCommandSpacing.MaximumMilliseconds.ToString()));
            Assert.That(sut.PauseDescription, Does.Not.Contain("5000"));
        });
    }
}
