using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>Forwards explicit task removal reported by Android's audio foreground service to the application lifecycle boundary.</summary>
public sealed class AndroidAppTaskRemovalAdapter : IAppTaskRemovalPort
{
    /// <inheritdoc />
    public event EventHandler? TaskRemoved
    {
        add => AudioPlaybackService.TaskRemoved += value;
        remove => AudioPlaybackService.TaskRemoved -= value;
    }
}
