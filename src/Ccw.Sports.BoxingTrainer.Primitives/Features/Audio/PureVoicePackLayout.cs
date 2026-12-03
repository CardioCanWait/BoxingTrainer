using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Deterministic mapping from a voice pack and semantic fragment to its place in the pack's folder tree:
/// <c>voices/{assetFolder}/{tone}/{category}/{name}/{take}</c> plus one of the supported audio extensions; the tone and take folders are left out for a key without them. The asset folder is a validated locale/person
/// pair and is independent of the pack's opaque stable id. Voice packs live either in app data
/// (downloaded) or in the app bundle (shipped), both using this same relative layout, so the platform adapters only decide the root. The asset folder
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
    /// <exception cref="ArgumentException">The asset folder is not a safe locale/person pair.</exception>
    public static string RelativePathWithoutExtension(string assetFolder, AudioFragmentKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!IsSafeAssetFolder(assetFolder))
        {
            throw new ArgumentException($"Voice asset folder '{assetFolder}' must be a valid locale/person pair.", nameof(assetFolder));
        }

        var tone = key.Tone is { } value ? value.ToString().ToLowerInvariant() + "/" : string.Empty;
        var take = key.Take is { } number ? "/" + number.ToString(CultureInfo.InvariantCulture) : string.Empty;
        return $"{RootFolder}/{assetFolder}/{tone}{key.Category.ToString().ToLowerInvariant()}/{key.Name}{take}";
    }

    /// <summary>All candidate relative paths of the fragment, one per supported extension, in preference order.</summary>
    public static IReadOnlyList<string> Candidates(string assetFolder, AudioFragmentKey key)
    {
        var stem = RelativePathWithoutExtension(assetFolder, key);
        return Extensions.Select(e => stem + e).ToArray();
    }

    /// <summary>True when <paramref name="assetFolder"/> is a safe locale and person folder pair.</summary>
    public static bool IsSafeAssetFolder(string? assetFolder)
    {
        if (string.IsNullOrEmpty(assetFolder) || assetFolder.Length > 64)
        {
            return false;
        }

        var separator = assetFolder.IndexOf('/');

        return separator > 0
            && separator < assetFolder.Length - 1
            && assetFolder.IndexOf('/', separator + 1) < 0
            && IsSafeLocale(assetFolder[..separator])
            && IsSafePathSegment(assetFolder[(separator + 1)..]);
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
        if (segment[0] == '.')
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
