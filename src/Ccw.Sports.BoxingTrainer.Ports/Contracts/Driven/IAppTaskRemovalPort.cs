namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>Reports when the operating system explicitly removes the app task, so active work can stop while normal backgrounding remains unaffected.</summary>
public interface IAppTaskRemovalPort
{
    /// <summary>Raised after the user removes the app task from the system's recent-apps list.</summary>
    event EventHandler? TaskRemoved;
}
