namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Something the coach says repeatedly around the calls: announcements and breathing reminders. Each line has one or more recorded wordings that the
/// execution engine rotates so it does not sound like the same signal (see the coach line catalogue in Primitives).
/// </summary>
public enum CoachLine
{
    /// <summary>A thirty second block starts.</summary>
    ThirtySecondsStart = 4,

    /// <summary>The finisher of the round starts.</summary>
    Finisher = 7,

    /// <summary>A rest starts.</summary>
    Rest = 8,

    /// <summary>The next round is coming.</summary>
    NextRound = 9,

    /// <summary>The last round is coming.</summary>
    LastRoundComing = 10,

    /// <summary>The last round starts.</summary>
    LastRound = 11,

    /// <summary>A reminder to breathe.</summary>
    Breathe = 13,
}
