using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the on-device store of the user's <see cref="AdaptationProfile"/> (what post-workout feedback has taught the app so far). Fully
/// offline. The store holds at most one profile document. Failures surface as <see cref="UserDataStoreException"/>; a failed read never overwrites the stored
/// data, and a write never destroys a document of a newer schema version; a corrupt document is moved aside to a <c>.corrupt</c> copy before being replaced.
/// </summary>
public interface ITrainingProfilePort
{
    /// <summary>Returns the stored profile, or null when no feedback was ever applied.</summary>
    /// <exception cref="UserDataStoreException">The stored document cannot be read.</exception>
    Task<AdaptationProfile?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the stored profile with <paramref name="profile"/>.</summary>
    /// <exception cref="UserDataStoreException">The store cannot be written, or holds a document of a newer schema version that this build must not overwrite.</exception>
    Task SaveAsync(AdaptationProfile profile, CancellationToken cancellationToken = default);
}
