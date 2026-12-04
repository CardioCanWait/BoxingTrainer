namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// How much faster than recorded the called moves are spoken at a pace. The voice keeps its normal speed up to the planned pace, because slowed down speech sounds
/// odd; above it the speed rises by the same ratio with every Faster step, up to a top that still sounds natural. The pitch is kept by the players. Used by the
/// workout engine, which asks the audio scheduler for this speed. Pure and deterministic.
/// </summary>
public static class PureSpeechSpeed
{
    /// <summary>The speed at the fastest step of the pace ladder, and the highest ever used.</summary>
    public const double Fastest = 1.3;

    /// <summary>The playback speed at <paramref name="pacePercent"/>; 1 is as recorded.</summary>
    public static double For(int pacePercent)
    {
        if (pacePercent <= PurePaceLadder.NominalPercent)
        {
            return 1;
        }

        var top = PurePaceLadder.AllSteps()[^1];
        var share = Math.Log((double)pacePercent / PurePaceLadder.NominalPercent) / Math.Log((double)top / PurePaceLadder.NominalPercent);
        return Math.Min(Fastest, Math.Pow(Fastest, share));
    }
}
