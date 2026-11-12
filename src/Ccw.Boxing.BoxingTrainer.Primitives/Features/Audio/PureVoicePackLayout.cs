using Ccw.Boxing.BoxingTrainer.Domain.Audio;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Deterministic mapping from a voice pack and semantic fragment to its place in the pack's folder tree:
/// <c>voices/{voiceId}/{category}/{name}</c> plus one of the supported audio extensions. Voice packs live either in app data (downloaded) or in
/// the app bundle (shipped), both using this same relative layout, so the platform adapters only decide the root. The voice id comes from a
/// manifest that may have been downloaded, so it is validated to be a single safe path segment before it ever reaches a file API.
/// </summary>
public static class PureVoicePackLayout
{
    /// <summary>Folder name that holds all voice packs under an app data or bundle root.</summary>
    public const string RootFolder = "voices";

    private static readonly string[] Extensions = [".m4a", ".mp3", ".ogg", ".wav"];
    private static readonly IReadOnlyList<string> ExtensionsView = Array.AsReadOnly(Extensions);

    /// <summary>Audio extensions a recording may have, in preference order.</summary>
    public static IReadOnlyList<string> SupportedExtensions => ExtensionsView;

    /// <summary>Relative path (forward slashes) of the fragment without extension.</summary>
    /// <exception cref="ArgumentException">The voice id is not a safe single path segment.</exception>
    public static string RelativePathWithoutExtension(string voiceId, AudioFragmentKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!IsSafeVoiceId(voiceId))
        {
            throw new ArgumentException($"Voice id '{voiceId}' must be 1-64 letters, digits, '-' , '_' or '.' and not start with a dot.", nameof(voiceId));
        }

        return $"{RootFolder}/{voiceId}/{key.Category.ToString().ToLowerInvariant()}/{key.Name}";
    }

    /// <summary>All candidate relative paths of the fragment, one per supported extension, in preference order.</summary>
    public static IReadOnlyList<string> Candidates(string voiceId, AudioFragmentKey key)
    {
        var stem = RelativePathWithoutExtension(voiceId, key);
        return Extensions.Select(e => stem + e).ToArray();
    }

    /// <summary>True when <paramref name="voiceId"/> is safe to use as one folder name.</summary>
    public static bool IsSafeVoiceId(string? voiceId)
    {
        if (string.IsNullOrEmpty(voiceId) || voiceId.Length > 64 || voiceId[0] == '.')
        {
            return false;
        }

        foreach (var c in voiceId)
        {
            var ok = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_' or '.';
            if (!ok)
            {
                return false;
            }
        }

        return true;
    }
}
