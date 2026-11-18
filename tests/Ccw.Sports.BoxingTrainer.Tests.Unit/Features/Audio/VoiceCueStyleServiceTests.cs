using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Verifies <see cref="VoiceCueStyleService"/> stores and reads the cue style through the app settings, defaulting to names.</summary>
[TestFixture]
public sealed class VoiceCueStyleServiceTests
{
    [Test]
    public void Query_NothingSaved_ReturnsNames() =>
        Assert.That(new VoiceCueStyleService(new InMemorySettings()).Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Names));

    [Test]
    public void Save_ThenQuery_ReturnsTheSavedStyleUnderTheDocumentedKey()
    {
        var settings = new InMemorySettings();
        var sut = new VoiceCueStyleService(settings);

        var saved = sut.Handle(new SaveVoiceCueStyleCommand(TechniqueCueStyle.Numbers));

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.EqualTo(TechniqueCueStyle.Numbers));
            Assert.That(sut.Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Numbers));
            Assert.That(settings.Values[VoiceCueSettingsKeys.CueStyle], Is.EqualTo("numbers"));
        });
    }

    [Test]
    public void Query_UnrecognizedStoredValue_FallsBackToNames()
    {
        var settings = new InMemorySettings();
        settings.SetString(VoiceCueSettingsKeys.CueStyle, "from-a-newer-app");

        Assert.That(new VoiceCueStyleService(settings).Handle(new GetVoiceCueStyleQuery()), Is.EqualTo(TechniqueCueStyle.Names));
    }

    [Test]
    public void Save_NullCommand_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new VoiceCueStyleService(new InMemorySettings()).Handle((SaveVoiceCueStyleCommand)null!));
}
