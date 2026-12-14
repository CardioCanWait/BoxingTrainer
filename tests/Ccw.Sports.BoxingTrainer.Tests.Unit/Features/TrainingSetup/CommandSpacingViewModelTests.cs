using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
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

        sut.PauseMilliseconds = 126;
        sut.LoadCommand.Execute(null);

        Assert.That(sut.PauseMilliseconds, Is.EqualTo(150));
        Assert.That(sut.PauseDescription, Does.Contain("150"));
    }

    [Test]
    public void Zero_IsSavedAndShownAsTheMinimum()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);
        sut.PauseMilliseconds = 250;
        sut.PauseMilliseconds = 0;

        Assert.That(Open(settings).PauseMilliseconds, Is.Zero);
    }

    [Test]
    public void FailedSave_RestoresThePreviouslySavedValue()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetInt(Arg.Any<string>(), Arg.Any<int>()).Returns(200);
        settings.When(s => s.SetInt(Arg.Any<string>(), Arg.Any<int>())).Do(_ => throw new InvalidOperationException("store down"));
        var sut = Open(settings);

        sut.PauseMilliseconds = 300;

        Assert.Multiple(() =>
        {
            Assert.That(sut.PauseMilliseconds, Is.EqualTo(200));
            Assert.That(sut.HasSaveFailed, Is.True);
        });
    }
}
