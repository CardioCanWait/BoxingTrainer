using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>When the coach speaks during rounds and rests.</summary>
[TestFixture]
public sealed class PureCoachScheduleTests
{
    private static TimeSpan S(int seconds) => TimeSpan.FromSeconds(seconds);

    private static IEnumerable<string> Describe(IEnumerable<CoachMark> marks) => marks.Select(m => $"{m.Offset.TotalSeconds}:{string.Join("+", m.Lines)}");

    [Test]
    public void ThreeMinuteRound_HasTimeCallsAtExpectedOffsets() =>
        Assert.That(Describe(PureCoachSchedule.RoundMarks(S(180), S(30))), Is.EqualTo(new[]
        {
            "60:TwoMinutesLeft", "120:OneMinuteLeft", "150:Finisher+ThirtySecondsStart", "160:TwentySecondsLeft", "170:TenSecondsLeft",
        }));

    [Test]
    public void TwoMinuteRound_SkipsTheTwoMinuteCall() =>
        Assert.That(Describe(PureCoachSchedule.RoundMarks(S(120), S(30))), Is.EqualTo(new[]
        {
            "60:OneMinuteLeft", "90:Finisher+ThirtySecondsStart", "100:TwentySecondsLeft", "110:TenSecondsLeft",
        }));

    [Test]
    public void RoundWithoutFinisher_StillCountsDown() =>
        Assert.That(Describe(PureCoachSchedule.RoundMarks(S(60), null)), Is.EqualTo(new[] { "30:ThirtySecondsLeft", "40:TwentySecondsLeft", "50:TenSecondsLeft" }));

    [Test]
    public void ShortRound_NeverMarksItsFirstSeconds() =>
        Assert.That(PureCoachSchedule.RoundMarks(S(25), null), Has.All.Matches<CoachMark>(m => m.Offset >= S(5)));

    [Test]
    public void Rest_AnnouncesLastRound() =>
        Assert.That(Describe(PureCoachSchedule.RestMarks(S(60), UpcomingBlock.LastRound)), Is.EqualTo(new[]
        {
            "0:Rest", "12:Breathe", "30:ThirtySecondsLeft", "40:LastRoundComing", "50:TenSecondsLeft",
        }));

    [Test]
    public void ShortRest_KeepsOnlyWhatFits()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(20), UpcomingBlock.Round)), Is.EqualTo(new[] { "0:Rest", "12:Breathe" }));
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(30), UpcomingBlock.Round)), Is.EqualTo(new[] { "0:Rest", "10:NextRound", "20:TenSecondsLeft" }));
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(60), UpcomingBlock.Other)), Has.None.Contains("NextRound").And.None.Contains("LastRoundComing"));
        });
    }

}
