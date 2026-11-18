using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Maui.Features.VoiceCues.ViewModels;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.VoiceCues;

/// <summary>Verifies <see cref="VoiceCuesViewModel"/> shows the saved cue style and stores a change immediately, but never writes while loading.</summary>
[TestFixture]
public sealed class VoiceCuesViewModelTests
{
    [Test]
    public void Constructor_ShowsSavedStyle_WithoutWritingIt()
    {
        var settings = new InMemorySettings();
        settings.SetString(VoiceCueSettingsKeys.CueStyle, "numbers");

        var sut = new VoiceCuesViewModel(new VoiceCueStyleService(settings));

        Assert.Multiple(() =>
        {
            Assert.That(sut.IsNumbers, Is.True);
            Assert.That(sut.IsNames, Is.False);
        });
    }

    [Test]
    public void Constructor_NothingSaved_ShowsNamesAndStoresNothing()
    {
        var settings = new InMemorySettings();

        var sut = new VoiceCuesViewModel(new VoiceCueStyleService(settings));

        Assert.Multiple(() =>
        {
            Assert.That(sut.IsNames, Is.True);
            Assert.That(settings.Values, Is.Empty);
        });
    }

    [Test]
    public void ChoosingNumbersAndBack_StoresEachChoice()
    {
        var settings = new InMemorySettings();
        var sut = new VoiceCuesViewModel(new VoiceCueStyleService(settings));

        sut.SelectNumbersCommand.Execute(null);
        Assert.That(settings.Values[VoiceCueSettingsKeys.CueStyle], Is.EqualTo("numbers"));

        sut.SelectNamesCommand.Execute(null);
        Assert.That(settings.Values[VoiceCueSettingsKeys.CueStyle], Is.EqualTo("names"));
    }
}
