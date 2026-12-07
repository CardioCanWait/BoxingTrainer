using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Raises the app task removal signal on demand so execution shutdown can be tested without an Android runtime.</summary>
internal sealed class RecordingAppTaskRemovalPort : IAppTaskRemovalPort
{
    public event EventHandler? TaskRemoved;

    public void RemoveTask() => TaskRemoved?.Invoke(this, EventArgs.Empty);
}
