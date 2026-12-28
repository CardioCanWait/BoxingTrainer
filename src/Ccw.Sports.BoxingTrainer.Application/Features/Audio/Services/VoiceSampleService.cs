using Ccw.Sports.BoxingTrainer.Application.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// Lets the user hear the chosen voice and style before training: it speaks <see cref="PureVoiceSample"/> through <see cref="AudioInstructionService"/>,
/// replacing a sample still playing. It reads the saved spacing from <see cref="CommandSpacingService"/> so its four example strikes use the same gap as a workout, and the saved speed from <see cref="VoiceSpeedService"/>.
/// It can play while a workout is paused in its settings screen; an actively running workout keeps ownership of the audio queue, and resuming the run cancels a sample on the shared queue.
/// </summary>
public sealed class VoiceSampleService(AudioInstructionService audio, VoiceCueStyleService style, ActiveWorkoutRegistry workouts,
    CommandSpacingService commandSpacing, VoiceSpeedService? voiceSpeed = null, PerformanceTimeService? performanceTime = null,
    TimeProvider? timeProvider = null)
{
    private readonly object _sampleGate = new();
    private CancellationTokenSource? _activeSample;

    /// <summary>Plays the sample; the task completes when it has been spoken or was not played.</summary>
    public async Task Handle(PlayVoiceSampleCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!workouts.AllowsExternalAudio)
        {
            return;
        }

        CancellationTokenSource sampleCancellation;
        lock (_sampleGate)
        {
            _activeSample?.Cancel();
            sampleCancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _activeSample = sampleCancellation;
            audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        }

        var sampleStyle = style.Handle(new GetVoiceCueStyleQuery());
        var sample = PureVoiceSample.Fragments(sampleStyle);
        var spacing = commandSpacing.Handle(new GetCommandSpacingQuery());
        var speed = PureSpeechSpeed.Commands(command.PacePercent, voiceSpeed?.Handle(new GetVoiceSpeedQuery()) ?? PureVoiceSpeed.DefaultPercent);
        var cue = new EnqueueAudioCueCommand(sample,
            FragmentGap: TimeSpan.FromMilliseconds(PurePaceLadder.PauseMilliseconds(spacing, command.PacePercent)), SpeechSpeed: speed);
        try
        {
            var first = await audio.Handle(cue, sampleCancellation.Token).ConfigureAwait(false);
            if (first.Outcome != AudioCueOutcome.Played)
            {
                return;
            }

            var multiplier = performanceTime?.Handle(new GetPerformanceTimeMultiplierQuery()) ?? PerformanceTimeMultiplier.DefaultPercent;
            var wait = PureCommandSchedule.CombinationPerformWait(PureVoiceSample.Techniques, SkillLevel.Intermediate, multiplier, command.PacePercent);
            await Task.Delay(wait, timeProvider ?? TimeProvider.System, sampleCancellation.Token).ConfigureAwait(false);
            if (workouts.AllowsExternalAudio)
            {
                await audio.Handle(cue with { Fragments = PureVoiceSample.ChangedFragments(sampleStyle), PlayCombinationChangeEffect = true }, sampleCancellation.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && sampleCancellation.IsCancellationRequested)
        {
            // A replacement sample or a resumed workout owns the shared audio queue now.
        }
        finally
        {
            lock (_sampleGate)
            {
                if (ReferenceEquals(_activeSample, sampleCancellation))
                {
                    _activeSample = null;
                }

                sampleCancellation.Dispose();
            }
        }
    }
}
