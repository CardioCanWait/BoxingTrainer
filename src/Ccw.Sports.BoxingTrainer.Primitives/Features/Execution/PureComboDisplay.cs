namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Where a move of the shown combination stands while the coach says it.</summary>
public enum ComboPartState
{
    /// <summary>The combination is not being said; every move looks the same.</summary>
    Idle,

    /// <summary>Already said.</summary>
    Spoken,

    /// <summary>Being said now.</summary>
    Current,

    /// <summary>Still to come.</summary>
    Upcoming,
}

/// <summary>How large the shown combination is written.</summary>
public enum ComboTextSize
{
    /// <summary>A short combination, in the largest type.</summary>
    Large,

    /// <summary>A longer one.</summary>
    Medium,

    /// <summary>A very long one.</summary>
    Small,
}

/// <summary>One move of the shown combination.</summary>
/// <param name="Text">The localized name of the move.</param>
/// <param name="State">How it is highlighted.</param>
public sealed record ComboPart(string Text, ComboPartState State);

/// <summary>
/// Decides how the combination on the workout screen looks: which move is highlighted, karaoke style, while the coach says it, and how large the text is so
/// that a long combination still leaves the rest of the screen visible. Deterministic; used by the workout screen's view model and its combination label.
/// </summary>
public static class PureComboDisplay
{
    /// <summary>What stands between two moves.</summary>
    public const string Separator = " – ";

    // Chosen so that, on a phone, a large or medium combination wraps to two lines at most.
    private const int LongestLarge = 32;
    private const int LongestMedium = 48;

    // The warm-up and cool-down add a button below, leaving no room for two lines of the largest type.
    private const int LongestLargeBesideBlockButton = 20;

    /// <summary>The moves the latest call said: the first <paramref name="calledMoves"/>, or all of them when that is zero or more than there are.</summary>
    public static IReadOnlyList<string> Called(IReadOnlyList<string> moves, int calledMoves)
    {
        ArgumentNullException.ThrowIfNull(moves);
        return calledMoves > 0 && calledMoves < moves.Count ? moves.Take(calledMoves).ToList() : moves;
    }

    /// <summary>The moves with their highlight; all idle when <paramref name="spokenMove"/> points at none of them.</summary>
    public static IReadOnlyList<ComboPart> Parts(IReadOnlyList<string> moves, int spokenMove)
    {
        ArgumentNullException.ThrowIfNull(moves);
        var speaking = spokenMove >= 0 && spokenMove < moves.Count;
        return moves.Select((move, position) => new ComboPart(move, !speaking ? ComboPartState.Idle
            : position < spokenMove ? ComboPartState.Spoken
            : position == spokenMove ? ComboPartState.Current
            : ComboPartState.Upcoming)).ToList();
    }

    /// <summary>
    /// The text size for these moves written on one line with their separators; the largest type is kept for shorter text when
    /// <paramref name="besideBlockButton"/> says the screen also shows the button that skips the warm-up or cool-down.
    /// </summary>
    public static ComboTextSize SizeOf(IReadOnlyList<string> moves, bool besideBlockButton = false)
    {
        ArgumentNullException.ThrowIfNull(moves);
        var length = moves.Sum(move => move.Length) + (Separator.Length * Math.Max(0, moves.Count - 1));
        var longestLarge = besideBlockButton ? LongestLargeBesideBlockButton : LongestLarge;
        return length <= longestLarge ? ComboTextSize.Large : length <= LongestMedium ? ComboTextSize.Medium : ComboTextSize.Small;
    }
}
