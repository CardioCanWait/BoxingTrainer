using System.Globalization;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Audio;

/// <summary>
/// Semantic identity of one spoken fragment, for example <c>technique.jab</c> or <c>duration.30-seconds</c>. It is the
/// only way the scheduler, the manifest and the player port refer to audio: a key says what is spoken, never where a
/// recording is stored, so voice packs, formats and delivery (bundled or downloaded) stay a platform concern.
/// The name part is lowercase ASCII letters, digits and single hyphens.
/// </summary>
public sealed record AudioFragmentKey
{
    /// <summary>Creates a validated key; the name must be lowercase kebab-case.</summary>
    public AudioFragmentKey(AudioFragmentCategory category, string name)
    {
        Category = Guard.Defined(category, nameof(category));
        Name = ValidateName(name);
    }

    /// <summary>Fragment family.</summary>
    public AudioFragmentCategory Category { get; }

    /// <summary>Kebab-case name unique within the category.</summary>
    public string Name { get; }

    /// <summary>Stable textual form <c>category.name</c>, suitable for logs and manifest wire formats.</summary>
    public string Value => string.Create(CultureInfo.InvariantCulture, $"{Category.ToString().ToLowerInvariant()}.{Name}");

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
