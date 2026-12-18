using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Counts how often a workout began and ended the platform audio session, and can be told to refuse.</summary>
internal sealed class RecordingAudioSession : IAudioSessionPort
{
    public bool IsExternalAudioPlaying { get; set; }

    public int Begins { get; private set; }

    public int Ends { get; private set; }

    public bool FailBegin { get; set; }

    public Task BeginAsync(CancellationToken cancellationToken)
    {
        Begins++;
        return FailBegin ? Task.FromException(new InvalidOperationException("session refused")) : Task.CompletedTask;
    }

    public Task EndAsync(CancellationToken cancellationToken)
    {
        Ends++;
        return Task.CompletedTask;
    }
}
