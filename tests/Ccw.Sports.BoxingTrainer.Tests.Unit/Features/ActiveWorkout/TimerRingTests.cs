using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;
using Microsoft.Maui.Graphics;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.ActiveWorkout;

/// <summary>
/// Checks which shapes <see cref="TimerRing"/> asks the canvas to draw for a given progress. MAUI draws an arc whose start and end angles coincide as nothing, so a
/// full ring must be a complete circle.
/// </summary>
[TestFixture]
public sealed class TimerRingTests
{
    private static readonly RectF Bounds = new(0, 0, 256, 256);

    [TestCase(1d)]
    [TestCase(1.5d)]
    public void Draw_WhenFull_DrawsCompleteCirclesInsteadOfAZeroLengthArc(double progress)
    {
        var canvas = DrawAt(progress);

        // The track, the glow and the ring itself.
        canvas.Received(3).DrawEllipse(Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>());
        canvas.DidNotReceiveWithAnyArgs().DrawArc(default, default, default, default, default, default, default, default);
    }

    [Test]
    public void Draw_WhenPartlyFilled_DrawsTheArcClockwiseFromTheTopOverTheTrack()
    {
        var canvas = DrawAt(0.25d);

        canvas.Received(1).DrawEllipse(Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>());
        canvas.Received(2).DrawArc(Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>(), Arg.Is(90f), Arg.Is(0f), Arg.Is(true), Arg.Is(false));
    }

    [Test]
    public void Draw_WhenEmpty_DrawsOnlyTheTrack()
    {
        var canvas = DrawAt(0d);

        canvas.Received(1).DrawEllipse(Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>(), Arg.Any<float>());
        canvas.DidNotReceiveWithAnyArgs().DrawArc(default, default, default, default, default, default, default, default);
    }

    private static ICanvas DrawAt(double progress)
    {
        var canvas = Substitute.For<ICanvas>();
        new TimerRing { Progress = progress }.Draw(canvas, Bounds);
        return canvas;
    }
}
