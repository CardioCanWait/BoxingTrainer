using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>Plays a choice through the shared queue without interrupting an active workout; a new preview replaces the previous one.</summary>
public sealed class CombinationCuePreviewService(AudioInstructionService audio, ActiveWorkoutRegistry workouts)
{
    /// <summary>Plays an effect without changing the saved choice.</summary>
    public async Task Handle(PreviewCombinationCueCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!workouts.AllowsExternalAudio)
        {
            return;
        }

        var preview = audio.BeginExternalPreview(cancellationToken);
        try
        {
            var result = await audio.Handle(new EnqueueAudioEffectCommand(command.Effect, () => workouts.AllowsExternalAudio), preview.Token).ConfigureAwait(false);
            if (result.Outcome == AudioCueOutcome.Failed)
            {
                throw new InvalidOperationException(result.FailureMessage ?? "The effect could not be played.");
            }
        }
        finally
        {
            audio.EndExternalPreview(preview);
        }
    }
}
