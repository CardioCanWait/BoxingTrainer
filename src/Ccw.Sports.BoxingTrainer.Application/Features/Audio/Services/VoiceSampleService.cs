using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>
/// Lets the user hear the chosen voice and style before training: it speaks <see cref="PureVoiceSample"/> through <see cref="AudioInstructionService"/>,
/// replacing a sample still playing. A running workout (see <see cref="ActiveWorkoutRegistry"/>) shares that queue, so no sample is played during one.
/// </summary>
public sealed class VoiceSampleService(AudioInstructionService audio, VoiceCueStyleService style, ActiveWorkoutRegistry workouts)
{
    private static readonly TimeSpan MovePause = TimeSpan.FromMilliseconds(300);

    /// <summary>Plays the sample; the task completes when it has been spoken or was not played.</summary>
    public async Task Handle(PlayVoiceSampleCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (workouts.Snapshot is { State: not (WorkoutExecutionState.Completed or WorkoutExecutionState.Interrupted) })
        {
            return;
        }

        audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        var sample = PureVoiceSample.Fragments(style.Handle(new GetVoiceCueStyleQuery()));
        await audio.Handle(new EnqueueAudioCueCommand(sample, FragmentGap: MovePause), ct).ConfigureAwait(false);
    }
}
