namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the platform's description of the installed app: the store version the user and the store listing know (<c>MAJOR.MINOR.PATCH</c>).
/// The update check compares it with the versions the release notes service lists.
/// </summary>
public interface IInstalledVersionPort
{
    /// <summary>Returns the installed version text, or null/blank when it cannot be determined (the update check then reports no update).</summary>
    string? GetInstalledVersion();
}
