using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>Checks cue selection, rollback and independent preview in workout settings.</summary>
[TestFixture]
public sealed class CombinationCueOptionsViewModelTests
{
    [Test]
    public void SelectionPersistsAndFailureRestoresTheSavedChoice()
    {
        var settings = new InMemorySettings();
        var rig = new ExecutionTestRig();
        var sut = Create(settings, rig, Substitute.For<IAppLogger>());
        sut.LoadCommand.Execute(null);
        var reload = sut.Options.Single(x => x.Effect == AudioEffectCue.SimpleReload);
        sut.SelectCommand.Execute(reload);
        Assert.That(new CombinationCueSelectionService(settings).Selected, Is.EqualTo(AudioEffectCue.SimpleReload));
        settings.Failing = true;
        var beep = sut.Options.Single(x => x.Effect == AudioEffectCue.SoftBeep);
        beep.IsSelected = true;
        sut.SelectCommand.Execute(beep);
        Assert.That(sut.HasSaveFailed, Is.True);
        Assert.That(sut.Options.Single(x => x.IsSelected).Effect, Is.EqualTo(AudioEffectCue.SimpleReload));
        sut.LoadCommand.Execute(null);
        Assert.That(sut.HasSaveFailed, Is.False);
    }

    [Test]
    public async Task PreviewDoesNotSelectAndPlaybackFailureIsLogged()
    {
        var settings = new InMemorySettings();
        var rig = new ExecutionTestRig();
        var logger = Substitute.For<IAppLogger>();
        var sut = Create(settings, rig, logger);
        sut.LoadCommand.Execute(null);
        var beep = sut.Options.Single(x => x.Effect == AudioEffectCue.SoftBeep);
        rig.Player.EffectFailure = new InvalidOperationException("failed playback");
        await sut.PreviewCommand.ExecuteAsync(beep);
        Assert.That(new CombinationCueSelectionService(settings).Selected, Is.EqualTo(AudioEffectCue.CombinationChange));
        logger.Received(1).Error("CombinationCue", "Playing the combination cue preview failed.", Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<string>());
    }

    private static CombinationCueOptionsViewModel Create(InMemorySettings settings, ExecutionTestRig rig, IAppLogger logger) =>
        new(new CombinationCueSelectionService(settings), new CombinationCuePreviewService(rig.Audio, rig.Registry), logger);
}
