using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// Lets the user hear the chosen voice and style before training: it speaks <see cref="PureVoiceSample"/> through <see cref="AudioInstructionService"/>,
/// replacing a sample still playing. It reads the saved spacing from <see cref="CommandSpacingService"/> so its two example commands use the same gap as a workout, and the saved speed from <see cref="VoiceSpeedService"/>.
/// It can play while a workout is paused in its settings screen; an actively running workout keeps ownership of the audio queue, and resuming the run cancels a sample on the shared queue.
/// </summary>
public sealed class VoiceSampleService(AudioInstructionService audio, VoiceCueStyleService style, ActiveWorkoutRegistry workouts, CommandSpacingService commandSpacing, VoiceSpeedService? voiceSpeed = null)
{
    /// <summary>Plays the sample; the task completes when it has been spoken or was not played.</summary>
    public async Task Handle(PlayVoiceSampleCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!workouts.AllowsExternalAudio)
        {
            return;
        }

        audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        var sample = PureVoiceSample.Fragments(style.Handle(new GetVoiceCueStyleQuery()));
        var spacing = commandSpacing.Handle(new GetCommandSpacingQuery());
        var speed = PureSpeechSpeed.Commands(command.PacePercent, voiceSpeed?.Handle(new GetVoiceSpeedQuery()) ?? PureVoiceSpeed.DefaultPercent);
        await audio.Handle(new EnqueueAudioCueCommand(sample, FragmentGap: TimeSpan.FromMilliseconds(PurePaceLadder.PauseMilliseconds(spacing, command.PacePercent)), SpeechSpeed: speed), ct).ConfigureAwait(false);
    }
}
