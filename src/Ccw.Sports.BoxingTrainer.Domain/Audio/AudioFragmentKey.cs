using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Semantic identity of one spoken fragment, for example <c>technique.jab</c> or <c>duration.30-seconds</c>. It is the
/// only way the scheduler, the manifest and the player port refer to audio: a key says what is spoken, never where a
/// recording is stored, so voice packs, formats and delivery (bundled or downloaded) stay a platform concern.
/// The name part is lowercase ASCII letters, digits and single hyphens. The optional <see cref="Tone"/> says how it is delivered; a key without one stands for
/// any recording of the line.
/// </summary>
public sealed record AudioFragmentKey
{
    /// <summary>Creates a validated key; the name must be lowercase kebab-case.</summary>
    public AudioFragmentKey(AudioFragmentCategory category, string name, VoiceTone? tone = null)
    {
        Tone = tone is { } value ? Guard.Defined(value, nameof(tone)) : null;
        Category = Guard.Defined(category, nameof(category));
        Name = ValidateName(name);
    }

    /// <summary>Fragment family.</summary>
    public AudioFragmentCategory Category { get; }

    /// <summary>Kebab-case name unique within the category.</summary>
    public string Name { get; }

    /// <summary>The delivery asked for or recorded; null when any recording of the line will do, or the voice pack records each line once.</summary>
    public VoiceTone? Tone { get; }

    /// <summary>Stable textual form <c>category.name</c>, followed by <c>@tone</c> when there is one, suitable for logs.</summary>
    public string Value => string.Create(CultureInfo.InvariantCulture, $"{Category.ToString().ToLowerInvariant()}.{Name}{(Tone is { } tone ? "@" + tone.ToString().ToLowerInvariant() : string.Empty)}");

    /// <summary>The same line in the given tone, or without one.</summary>
    public AudioFragmentKey WithTone(VoiceTone? tone) => tone == Tone ? this : new AudioFragmentKey(Category, Name, tone);

    /// <inheritdoc />
    public override string ToString() => Value;

    private static string ValidateName(string name)
    {
        Guard.NotBlank(name, nameof(name));
        var previousHyphen = true; // a leading hyphen is rejected the same way as a doubled one
        foreach (var c in name)
        {
            var isHyphen = c == '-';
            var valid = c is >= 'a' and <= 'z' or >= '0' and <= '9' || isHyphen && !previousHyphen;
            if (!valid)
            {
                throw new DomainValidationException($"{nameof(name)} '{name}' must be lowercase kebab-case.");
            }

            previousHyphen = isHyphen;
        }

        if (previousHyphen)
        {
            throw new DomainValidationException($"{nameof(name)} '{name}' must not end with a hyphen.");
        }

        return name;
    }
}
