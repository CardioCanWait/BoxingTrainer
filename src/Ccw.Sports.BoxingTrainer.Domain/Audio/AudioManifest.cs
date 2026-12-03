using System.Collections.Frozen;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Describes one voice pack: which semantic fragments it can speak and how long each takes. It deliberately carries
/// no file names, URLs or formats; the platform audio adapter resolves a <see cref="AudioFragmentKey"/> to whatever
/// storage the voice pack uses. The manifest is immutable and snapshots its entries, so the scheduler can rely on it
/// while a newer pack is being downloaded. <see cref="FindMissing"/> tells tooling which required keys a pack lacks.
/// A pack can speak a line when it has any recording of it: <see cref="TryResolve"/> picks the one closest to the tone asked for.
/// </summary>
public sealed class AudioManifest
{
    private readonly FrozenDictionary<AudioFragmentKey, AudioFragmentTiming> _entries;

    /// <summary>Creates a manifest for a voice pack identified by <paramref name="voiceId"/> and BCP-47 <paramref name="locale"/>.</summary>
    public AudioManifest(string voiceId, string locale, IEnumerable<KeyValuePair<AudioFragmentKey, AudioFragmentTiming>> entries, string? assetFolder = null)
    {
        VoiceId = Guard.NotBlank(voiceId, nameof(voiceId));
        Locale = ValidateLocale(locale);
        AssetFolder = Guard.NotBlank(assetFolder ?? voiceId, nameof(assetFolder));
        ArgumentNullException.ThrowIfNull(entries);

        var map = new Dictionary<AudioFragmentKey, AudioFragmentTiming>();
        foreach (var (key, timing) in entries)
        {
            if (key is null || timing is null)
            {
                throw new DomainValidationException("Manifest entries must have a key and timing.");
            }

            if (!map.TryAdd(key, timing))
            {
                throw new DomainValidationException($"Manifest contains duplicate fragment '{key}'.");
            }
        }

        _entries = map.ToFrozenDictionary();
    }

    /// <summary>Stable identifier of the voice pack.</summary>
    public string VoiceId { get; }

    /// <summary>BCP-47 language tag the pack is spoken in, for example <c>en-US</c> or <c>zh-Hans</c>; the structure is validated, not membership in the IANA registry.</summary>
    public string Locale { get; }

    /// <summary>Relative asset folder selected by the pack manifest, independent of its stable identifier.</summary>
    public string AssetFolder { get; }

    /// <summary>Number of fragments in the pack.</summary>
    public int Count => _entries.Count;

    /// <summary>All fragment keys in the pack, as recorded.</summary>
    public IEnumerable<AudioFragmentKey> Keys => _entries.Keys;

    /// <summary>True when the pack can speak <paramref name="key"/>, in its tone or another.</summary>
    public bool Contains(AudioFragmentKey key) => TryResolve(key, out _);

    /// <summary>
    /// Finds the recording to play for <paramref name="key"/>: the one in its tone, otherwise the nearest other recording of the same line. A quiet line is never
    /// replaced by a shout while anything else exists.
    /// </summary>
    public bool TryResolve(AudioFragmentKey key, out AudioFragmentKey recorded)
    {
        ArgumentNullException.ThrowIfNull(key);
        foreach (var tone in Preference(key.Tone))
        {
            var candidate = key.WithTone(tone);
            if (_entries.ContainsKey(candidate))
            {
                recorded = candidate;
                return true;
            }
        }

        recorded = null!;
        return false;
    }

    /// <summary>Looks up the timing of the recording <see cref="TryResolve"/> picks for a fragment.</summary>
    public bool TryGetTiming(AudioFragmentKey key, out AudioFragmentTiming timing)
    {
        if (TryResolve(key, out var recorded))
        {
            timing = _entries[recorded];
            return true;
        }

        timing = null!;
        return false;
    }

    /// <summary>Returns the distinct keys from <paramref name="required"/> that this pack cannot speak, in first-seen order.</summary>
    public IReadOnlyList<AudioFragmentKey> FindMissing(IEnumerable<AudioFragmentKey> required)
    {
        ArgumentNullException.ThrowIfNull(required);
        return required.Where(k => !Contains(k)).Distinct().ToArray();
    }

    private static VoiceTone?[] Preference(VoiceTone? asked) => asked switch
    {
        VoiceTone.Calm => [VoiceTone.Calm, VoiceTone.Motivating, null, VoiceTone.Command],
        VoiceTone.Motivating => [VoiceTone.Motivating, VoiceTone.Calm, null, VoiceTone.Command],
        VoiceTone.Command => [VoiceTone.Command, null, VoiceTone.Motivating, VoiceTone.Calm],
        _ => [null, VoiceTone.Command, VoiceTone.Motivating, VoiceTone.Calm],
    };

    private static string ValidateLocale(string locale)
    {
        Guard.NotBlank(locale, nameof(locale));
        var subtags = locale.Split('-');
        var valid = subtags[0].Length is >= 2 and <= 3 && subtags[0].All(char.IsAsciiLetter);
        foreach (var subtag in subtags.Skip(1))
        {
            valid &= subtag.Length is >= 1 and <= 8 && subtag.All(char.IsAsciiLetterOrDigit);
        }

        return valid ? locale : throw new DomainValidationException($"{nameof(locale)} '{locale}' is not a well-formed BCP-47 language tag.");
    }
}
