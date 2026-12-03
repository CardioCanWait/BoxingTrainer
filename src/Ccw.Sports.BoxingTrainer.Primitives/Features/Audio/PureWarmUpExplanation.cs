using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// The recording keys of the talk the coach gives during the warm-up about how the workout works: the parts in the order they are told, and the "almost there"
/// call that ends an exercise during which a part was told. Like <see cref="PureCoachLines"/>, a part is one key and its wordings are takes of that key in the
/// voice pack. Only the example of naming a side depends on the fighter's stance. Pure and deterministic.
/// </summary>
public static class PureWarmUpExplanation
{
    private const string OrthodoxExample = "explain-same-side-orthodox";
    private const string SouthpawExample = "explain-same-side-southpaw";

    private static readonly string[] BeforeExample =
    [
        "explain-calls", "explain-where", "explain-moving", "explain-head",
        "explain-numbers-straight", "explain-numbers-hooks", "explain-numbers-uppercuts", "explain-sides",
    ];

    private static readonly string[] AfterExample = ["explain-focus", "explain-technique", "explain-pace"];

    /// <summary>The call that replaces the "seconds left" lines on an exercise that carries a part.</summary>
    public static AudioFragmentKey AlmostThere { get; } = Transition("almost-there");

    /// <summary>The parts of the explanation for a fighter's stance, in the order they are told.</summary>
    public static IReadOnlyList<AudioFragmentKey> Parts(FighterStance stance) =>
        [.. BeforeExample.Append(stance == FighterStance.Southpaw ? SouthpawExample : OrthodoxExample).Concat(AfterExample).Select(Transition)];

    /// <summary>Every key a voice pack needs for the explanation.</summary>
    public static IReadOnlyList<AudioFragmentKey> AllKeys() => [.. Parts(FighterStance.Orthodox), Transition(SouthpawExample), AlmostThere];

    private static AudioFragmentKey Transition(string name) => new(AudioFragmentCategory.Transition, name);
}
