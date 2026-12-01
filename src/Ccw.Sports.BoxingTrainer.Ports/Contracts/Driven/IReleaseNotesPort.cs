using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the shared release notes service (static JSON files on a public host that serves the release notes of all Cardio Can Wait apps, one folder
/// per app and per language). It answers which versions of this app were released and what each of them changed. Implementations pick the language folder for the
/// requested language and fall back to English when there is none, check what they download (size, hash, format), and return null when the service is not configured
/// or answers with an error or unusable data; transport failures (no network, timeout) surface as exceptions for the caller to handle.
/// </summary>
public interface IReleaseNotesPort
{
    /// <summary>
    /// Returns the list of released versions for <paramref name="language"/> (a language code such as <c>pt-BR</c>; the served language is in
    /// <see cref="ReleaseIndex.Language"/>), or null if there is no usable answer.
    /// </summary>
    Task<ReleaseIndex?> GetIndexAsync(string language, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the notes of <paramref name="version"/> from the language folder of <paramref name="index"/> (the value returned by <see cref="GetIndexAsync"/>), or null
    /// if the version is not listed or its file is unusable.
    /// </summary>
    Task<AppRelease?> GetReleaseAsync(ReleaseIndex index, AppVersion version, CancellationToken cancellationToken = default);
}
