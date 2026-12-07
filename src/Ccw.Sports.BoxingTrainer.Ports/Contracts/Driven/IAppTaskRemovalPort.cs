namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>Reports explicit operating-system task removal and completes after active work has stopped and saved its checkpoint.</summary>
public interface IAppTaskRemovalPort
{
    /// <summary>Raised after the user removes the app task from Recents; handlers complete after the active run has been interrupted.</summary>
    event Func<Task>? TaskRemoved;
}
