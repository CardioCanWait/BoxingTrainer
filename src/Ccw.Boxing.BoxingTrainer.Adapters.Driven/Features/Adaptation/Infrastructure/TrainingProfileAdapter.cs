using Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Adaptation;

namespace Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Adaptation.Infrastructure;

/// <summary>
/// <see cref="ITrainingProfilePort"/> over a single JSON file (<c>training-profile.json</c>) in the <see cref="UserDataStorageLocation"/>. Serialization and
/// schema versioning are done by <see cref="PureTrainingProfileJson"/>; this class only does the file I/O through the shared <see cref="JsonDocumentFile"/>
/// (atomic writes, corruption quarantine, newer-schema protection). Fully offline. Register as a singleton: it owns the lock that serialises access to its file.
/// </summary>
public sealed class TrainingProfileAdapter(UserDataStorageLocation location) : ITrainingProfilePort
{
    /// <summary>File name of the profile document.</summary>
    public const string FileName = "training-profile.json";

    private readonly JsonDocumentFile _file = new(location.PathOf(FileName));

    /// <inheritdoc />
    public Task<AdaptationProfile?> LoadAsync(CancellationToken cancellationToken = default) =>
        _file.ReadAsync<AdaptationProfile?>(PureTrainingProfileJson.Deserialize, null, cancellationToken);

    /// <inheritdoc />
    public Task SaveAsync(AdaptationProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return _file.UpdateAsync<AdaptationProfile?>(PureTrainingProfileJson.Deserialize, null, _ => PureTrainingProfileJson.Serialize(profile), cancellationToken);
    }
}
