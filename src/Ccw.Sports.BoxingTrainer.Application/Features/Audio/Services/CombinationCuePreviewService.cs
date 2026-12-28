using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;

/// <summary>Plays a choice through the shared queue without interrupting an active workout; a new preview replaces the previous one.</summary>
public sealed class CombinationCuePreviewService(AudioInstructionService audio, ActiveWorkoutRegistry workouts)
{
    private readonly object _gate = new();
    private CancellationTokenSource? _active;

    /// <summary>Plays an effect without changing the saved choice.</summary>
    public async Task Handle(PreviewCombinationCueCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!workouts.AllowsExternalAudio)
        {
            return;
        }

        CancellationTokenSource preview;
        lock (_gate)
        {
            _active?.Cancel();
            preview = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _active = preview;
            audio.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        }

        try
        {
            await audio.Handle(new EnqueueAudioEffectCommand(command.Effect), preview.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                if (ReferenceEquals(_active, preview))
                {
                    _active = null;
                }
                preview.Dispose();
            }
        }
    }
}
