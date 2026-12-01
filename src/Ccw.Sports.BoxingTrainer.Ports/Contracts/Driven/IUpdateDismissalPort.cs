using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to device storage for the one thing the update pop-up remembers: the newest version the user dismissed it for. The pop-up then stays away until an
/// even newer version is released. Implementations never throw for unreadable or missing data (that is "nothing dismissed").
/// </summary>
public interface IUpdateDismissalPort
{
    /// <summary>Returns the newest version the user dismissed the pop-up for, or null when none (or the stored value is unreadable).</summary>
    AppVersion? GetDismissedVersion();

    /// <summary>Remembers that the user dismissed the pop-up for <paramref name="version"/>.</summary>
    void SetDismissedVersion(AppVersion version);
}
