using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// <see cref="IUserPreferencesPort"/> over a single JSON file (<c>preferences.json</c>) in the <see cref="UserDataStorageLocation"/>. Serialization and
/// schema versioning are done by <see cref="PureUserPreferencesJson"/>; this class only does the file I/O through <see cref="JsonDocumentFile"/>.
/// Fully offline. Register as a singleton: it owns the lock that serialises access to its file.
/// </summary>
public sealed class UserPreferencesAdapter(UserDataStorageLocation location) : IUserPreferencesPort
{
    /// <summary>File name of the preferences document.</summary>
    public const string FileName = "preferences.json";

    private readonly JsonDocumentFile _file = new(location.PathOf(FileName));

    /// <inheritdoc />
    public Task<UserPreferences?> LoadAsync(CancellationToken cancellationToken = default) =>
        _file.ReadAsync<UserPreferences?>(PureUserPreferencesJson.Deserialize, null, cancellationToken);

    /// <inheritdoc />
    public Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        return _file.UpdateAsync<UserPreferences?>(PureUserPreferencesJson.Deserialize, null, _ => PureUserPreferencesJson.Serialize(preferences), cancellationToken);
    }
}
