using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>The settings switch for the warm-up explanation: on until switched off, saved at once, and showing the stored value when saving fails.</summary>
[TestFixture]
public sealed class WarmUpExplanationViewModelTests
{
    private static WarmUpExplanationViewModel Open(ISettings settings) => new(new WarmUpExplanationService(settings), Substitute.For<IAppLogger>());

    [Test]
    public void SwitchingOff_IsSavedAndShownAgain()
    {
        var settings = new InMemorySettings();
        var sut = Open(settings);
        Assert.That(sut.IsOn, Is.True);

        sut.IsOn = false;

        Assert.Multiple(() =>
        {
            Assert.That(Open(settings).IsOn, Is.False);
            Assert.That(sut.HasSaveFailed, Is.False);
        });
    }

    [Test]
    public void LoadingAgain_ShowsTheStoredValueWithoutAnOldError()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetBool(Arg.Any<string>(), Arg.Any<bool>()).Returns(true);
        settings.When(s => s.SetBool(Arg.Any<string>(), Arg.Any<bool>())).Do(_ => throw new InvalidOperationException("store down"));
        var sut = Open(settings);
        sut.IsOn = false;

        sut.LoadCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(sut.IsOn, Is.True);
            Assert.That(sut.HasSaveFailed, Is.False);
        });
    }

    [Test]
    public void WhenSavingFails_TheStoredValueIsShownWithAnError()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetBool(Arg.Any<string>(), Arg.Any<bool>()).Returns(true);
        settings.When(s => s.SetBool(Arg.Any<string>(), Arg.Any<bool>())).Do(_ => throw new InvalidOperationException("store down"));
        var sut = Open(settings);
        var changes = new List<string?>();
        sut.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        sut.IsOn = false;

        Assert.Multiple(() =>
        {
            Assert.That(sut.IsOn, Is.True);
            Assert.That(sut.HasSaveFailed, Is.True);
            Assert.That(changes, Does.Contain(nameof(WarmUpExplanationViewModel.IsOn)), "the switch has to flip back");
        });
    }
}
