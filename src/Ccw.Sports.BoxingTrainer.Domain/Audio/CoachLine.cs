namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Something the coach says repeatedly around the calls: time calls, announcements and breathing reminders. Each line has one or more recorded wordings that the
/// execution engine rotates so it does not sound like the same signal (see the coach line catalogue in Primitives).
/// </summary>
public enum CoachLine
{
    /// <summary>Two minutes of the round remain.</summary>
    TwoMinutesLeft = 1,

    /// <summary>One minute of the round remains.</summary>
    OneMinuteLeft = 2,

    /// <summary>Thirty seconds remain.</summary>
    ThirtySecondsLeft = 3,

    /// <summary>A thirty second block starts.</summary>
    ThirtySecondsStart = 4,

    /// <summary>Twenty seconds remain.</summary>
    TwentySecondsLeft = 5,

    /// <summary>Ten seconds remain.</summary>
    TenSecondsLeft = 6,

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

    /// <summary>The easy shadow boxing of the warm-up starts.</summary>
    WarmUpShadow = 12,

    /// <summary>A reminder to breathe.</summary>
    Breathe = 13,
}
