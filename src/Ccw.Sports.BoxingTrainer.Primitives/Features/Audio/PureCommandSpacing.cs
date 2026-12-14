namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>Defines the saved coach-command pause range and snaps user values to its supported 50 ms steps.</summary>
public static class PureCommandSpacing
{
    /// <summary>The shortest supported pause and the default that preserves current playback.</summary>
    public const int MinimumMilliseconds = 0;

    /// <summary>The longest pause offered by the training settings slider.</summary>
    public const int MaximumMilliseconds = 1000;

    /// <summary>The interval between available slider values.</summary>
    public const int StepMilliseconds = 50;

    /// <summary>Returns a value in range, rounded to the closest supported slider step.</summary>
    public static int NormalizeMilliseconds(int milliseconds)
    {
        var bounded = Math.Clamp(milliseconds, MinimumMilliseconds, MaximumMilliseconds);
        var steps = (int)Math.Round(bounded / (double)StepMilliseconds, MidpointRounding.AwayFromZero);
        return Math.Clamp(steps * StepMilliseconds, MinimumMilliseconds, MaximumMilliseconds);
    }
}
