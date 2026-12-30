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
    public void ThreeMinuteRound_AnnouncesOnlyItsFinisher() =>
        Assert.That(Describe(PureCoachSchedule.RoundMarks(S(180), S(30))), Is.EqualTo(new[]
        {
            "150:Finisher+ThirtySecondsStart",
        }));

    [Test]
    public void TwoMinuteRound_SkipsTheTwoMinuteCall() =>
        Assert.That(Describe(PureCoachSchedule.RoundMarks(S(120), S(30))), Is.EqualTo(new[]
        {
            "90:Finisher+ThirtySecondsStart",
        }));

    [Test]
    public void RoundWithoutFinisher_HasNoRemainingTimeCalls() =>
        Assert.That(PureCoachSchedule.RoundMarks(S(60), null), Is.Empty);

    [Test]
    public void FinisherStartingInTheFirstFiveSeconds_IsNotAnnounced() =>
        Assert.That(PureCoachSchedule.RoundMarks(S(25), S(22)), Is.Empty);

    [Test]
    public void Rest_AnnouncesLastRound() =>
        Assert.That(Describe(PureCoachSchedule.RestMarks(S(60), UpcomingBlock.LastRound)), Is.EqualTo(new[]
        {
            "0:Rest", "40:LastRoundComing",
        }));

    [Test]
    public void ShortRest_KeepsOnlyWhatFits()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(20), UpcomingBlock.Round)), Is.EqualTo(new[] { "0:Rest" }));
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(30), UpcomingBlock.Round)), Is.EqualTo(new[] { "0:Rest", "10:NextRound" }));
            Assert.That(Describe(PureCoachSchedule.RestMarks(S(60), UpcomingBlock.Other)), Has.None.Contains("NextRound").And.None.Contains("LastRoundComing"));
        });
    }

}
