using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>Keeps the newest version the user dismissed the "new version" pop-up for in app-scoped preferences (<see cref="ISettings"/>) as <c>MAJOR.MINOR.PATCH</c>, so the choice survives app restarts. An unreadable value counts as "nothing dismissed".</summary>
public sealed class SettingsUpdateDismissalAdapter(ISettings settings) : IUpdateDismissalPort
{
    /// <summary>The preference key the dismissed version is stored under.</summary>
    public const string Key = "appupdate.dismissedVersion";

    /// <inheritdoc />
    public AppVersion? GetDismissedVersion() =>
        PureAppVersion.TryParse(settings.GetString(Key, string.Empty), out var version) ? version : null;

    /// <inheritdoc />
    public void SetDismissedVersion(AppVersion version) => settings.SetString(Key, version.ToString());
}
