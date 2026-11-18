using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Deterministic mapping from a voice pack and semantic fragment to its place in the pack's folder tree:
/// <c>voices/{voiceId}/{category}/{name}</c> plus one of the supported audio extensions. A legacy voice id is one safe path segment; a
/// language-specific id is a validated <c>locale/speaker</c> pair and therefore maps to nested folders. Voice packs live either in app data
/// (downloaded) or in the app bundle (shipped), both using this same relative layout, so the platform adapters only decide the root. The voice id
/// comes from a manifest that may have been downloaded, so it is validated before it ever reaches a file API.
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
            throw new ArgumentException($"Voice id '{voiceId}' must be a safe path segment or a valid locale/speaker pair.", nameof(voiceId));
        }

        return $"{RootFolder}/{voiceId}/{key.Category.ToString().ToLowerInvariant()}/{key.Name}";
    }

    /// <summary>All candidate relative paths of the fragment, one per supported extension, in preference order.</summary>
    public static IReadOnlyList<string> Candidates(string voiceId, AudioFragmentKey key)
    {
        var stem = RelativePathWithoutExtension(voiceId, key);
        return Extensions.Select(e => stem + e).ToArray();
    }

    /// <summary>True when <paramref name="voiceId"/> is a safe legacy folder name or a locale and speaker pair.</summary>
    public static bool IsSafeVoiceId(string? voiceId)
    {
        if (string.IsNullOrEmpty(voiceId) || voiceId.Length > 64)
        {
            return false;
        }

        var separator = voiceId.IndexOf('/');
        if (separator < 0)
        {
            return IsSafePathSegment(voiceId);
        }

        return separator > 0
            && separator < voiceId.Length - 1
            && voiceId.IndexOf('/', separator + 1) < 0
            && IsSafeLocale(voiceId[..separator])
            && IsSafePathSegment(voiceId[(separator + 1)..]);
    }

    private static bool IsSafeLocale(string locale)
    {
        var subtags = locale.Split('-');
        if (subtags[0].Length is < 2 or > 3 || !subtags[0].All(char.IsAsciiLetter))
        {
            return false;
        }

        return subtags.Skip(1).All(subtag => subtag.Length is >= 1 and <= 8 && subtag.All(char.IsAsciiLetterOrDigit));
    }

    private static bool IsSafePathSegment(string segment)
    {
        if (segment.Length is 0 or > 64 || segment[0] == '.' || segment is "." or "..")
        {
            return false;
        }

        foreach (var c in segment)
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
