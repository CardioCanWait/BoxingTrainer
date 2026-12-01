using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>Reports the installed app's store version (<c>AppInfo.VersionString</c>, the version the store listing shows) for <see cref="IInstalledVersionPort"/>; null when the platform cannot say.</summary>
public sealed class InstalledVersionAdapter : IInstalledVersionPort
{
    /// <inheritdoc />
    public string? GetInstalledVersion() => AppInfo.Current.VersionString;
}
