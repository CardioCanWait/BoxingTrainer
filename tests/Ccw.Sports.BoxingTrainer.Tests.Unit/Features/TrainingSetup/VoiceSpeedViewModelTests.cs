using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Verifies that the Voice speed slider snaps, persists, reloads and restores its saved value after a failed write.</summary>
[TestFixture]
public sealed class VoiceSpeedViewModelTests
{
    private static VoiceSpeedViewModel Open(ISettings settings) => new(new VoiceSpeedService(settings), Substitute.For<IAppLogger>());

    [Test]
    public void SliderValue_IsSnappedAndPersistsAcrossReload()
    {
        var sut = Open(new InMemorySettings());

        sut.SliderPosition = 123;
        sut.LoadCommand.Execute(null);

        Assert.That(sut.SpeedPercent, Is.EqualTo(125));
        Assert.That(sut.SpeedDescription, Does.Contain("125"));
    }

    [Test]
    public void Default_UsesConfiguredDefaultSpeed()
    {
        var sut = Open(new InMemorySettings());

        Assert.Multiple(() =>
        {
            Assert.That(sut.SpeedPercent, Is.EqualTo(PureVoiceSpeed.DefaultPercent));
            Assert.That(sut.SliderPosition, Is.EqualTo(PureVoiceSpeed.DefaultPercent));
        });
    }

    [Test]
    public void UsualSpeed_IsSavedAgainAfterSpeedingUp()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);
        sut.SliderPosition = 140;
        sut.SliderPosition = 100;

        Assert.That(Open(settings).SpeedPercent, Is.EqualTo(100));
    }

    [Test]
    public void FailedSave_RestoresThePreviouslySavedValue()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetInt(Arg.Any<string>(), Arg.Any<int>()).Returns(120);
        settings.When(s => s.SetInt(Arg.Any<string>(), Arg.Any<int>())).Do(_ => throw new InvalidOperationException("store down"));
        var sut = Open(settings);
        var changedProperties = new List<string?>();
        sut.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        sut.SliderPosition = 145;

        Assert.Multiple(() =>
        {
            Assert.That(sut.SpeedPercent, Is.EqualTo(120));
            Assert.That(sut.SliderPosition, Is.EqualTo(120));
            Assert.That(sut.HasSaveFailed, Is.True);
            Assert.That(changedProperties, Does.Contain(nameof(sut.SliderPosition)));
        });
    }

    [Test]
    public void Slider_DragMovesSmoothlyThenSnapsToSavedStepOnRelease()
    {
        var sut = Open(new InMemorySettings());

        sut.SliderPosition = 132;
        Assert.Multiple(() =>
        {
            Assert.That(sut.SliderPosition, Is.EqualTo(132));
            Assert.That(sut.SpeedPercent, Is.EqualTo(130));
        });

        sut.SnapCommand.Execute(null);

        Assert.That(sut.SliderPosition, Is.EqualTo(130));
    }

    [Test]
    public void SliderRange_CoversEveryReachableEffectivePaceSpeed()
    {
        var sut = Open(new InMemorySettings());

        Assert.Multiple(() =>
        {
            Assert.That(sut.MinimumPercent, Is.LessThanOrEqualTo(sut.SliderPosition));
            Assert.That(sut.MaximumPercent, Is.GreaterThanOrEqualTo(sut.SliderPosition));
            Assert.That(sut.MinimumPercent, Is.EqualTo(100));
            Assert.That(sut.MaximumPercent, Is.EqualTo(135));
        });

        sut.SetPace(200);

        Assert.Multiple(() =>
        {
            Assert.That(sut.MinimumPercent, Is.EqualTo(119));
            Assert.That(sut.MaximumPercent, Is.EqualTo(154));
            Assert.That(sut.SliderPosition, Is.InRange(sut.MinimumPercent, sut.MaximumPercent));
        });
    }

    [Test]
    public void SliderDescription_ShowsTheSupportedValueWhileDraggingPastTheSavedLimit()
    {
        var sut = Open(new InMemorySettings());

        sut.SliderPosition = 800;

        Assert.Multiple(() =>
        {
            Assert.That(sut.SpeedPercent, Is.EqualTo(PureVoiceSpeed.MaximumPercent));
            Assert.That(sut.SpeedDescription, Does.Contain(PureVoiceSpeed.MaximumPercent.ToString()));
            Assert.That(sut.SpeedDescription, Does.Not.Contain("800"));
        });
    }

    [Test]
    public void PaceCap_DoesNotDowngradeTheSavedVoiceSpeedBaseline()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);
        sut.SliderPosition = 135;

        sut.SetPace(220);
        sut.SliderPosition = 154;

        Assert.That(Open(settings).SpeedPercent, Is.EqualTo(135));
    }
}
