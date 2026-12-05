using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Generation;

/// <summary>Pins the approved timing rules of called combinations: pause between spoken moves and time left to perform them.</summary>
[TestFixture]
public sealed class CallTimingTests
{
    private static TechniqueDefinition[] JabCrossHook() =>
        [.. new[] { "jab", "cross", "lead-hook" }.Select(TechniqueCatalog.Default.Get)];

    [TestCase(SkillLevel.Beginner, 5200)]
    [TestCase(SkillLevel.Intermediate, 3900)]
    [TestCase(SkillLevel.Advanced, 3000)]
    public void Perform_JabCrossHook_ByLevel(SkillLevel skill, int milliseconds) =>
        Assert.That(CallTiming.Perform(JabCrossHook(), skill, intensity: 5, memorised: false), Is.EqualTo(TimeSpan.FromMilliseconds(milliseconds)));

    [Test]
    public void Perform_Memorised_NeedsOnlyAShortRecall() =>
        // 0.2 s recall + 2.2 s of moves x 1.5 + 0.8 s reset.
        Assert.That(CallTiming.Perform(JabCrossHook(), SkillLevel.Beginner, 5, memorised: true), Is.EqualTo(TimeSpan.FromMilliseconds(4300)));

    [Test]
    public void Perform_HigherIntensity_ShortensOnlyTheReset() =>
        // Intensity 10 multiplies the 0.8 s reset by 0.7: 5150 ms - 240 ms, rounded up to 100 ms.
        Assert.That(CallTiming.Perform(JabCrossHook(), SkillLevel.Beginner, 10, memorised: false), Is.EqualTo(TimeSpan.FromMilliseconds(5000)));

    [TestCase("switch-kick", 1900)]
    [TestCase("rear-middle-kick", 1500)]
    [TestCase("lead-teep", 1200)]
    [TestCase("rear-knee", 1200)]
    [TestCase("rear-elbow", 900)]
    [TestCase("body-cross", 900)]
    [TestCase("rear-uppercut", 850)]
    [TestCase("slip", 800)]
    [TestCase("step-back", 800)]
    public void Perform_UsesTheTimeOfEachMove(string techniqueId, int moveMilliseconds)
    {
        var perform = CallTiming.Perform([TechniqueCatalog.Default.Get(techniqueId)], SkillLevel.Advanced, 5, memorised: false);

        // Advanced, one move: 350 ms recall + move x 0.95 + 400 ms reset, rounded up to 100 ms.
        var expected = Math.Ceiling((350 + (moveMilliseconds * 0.95) + 400) / 100d) * 100;
        Assert.That(perform.TotalMilliseconds, Is.EqualTo(expected));
    }

    [TestCase(SkillLevel.Beginner, 450)]
    [TestCase(SkillLevel.Intermediate, 250)]
    [TestCase(SkillLevel.Advanced, 120)]
    public void MovePause_IsLongestForBeginners(SkillLevel skill, int milliseconds) =>
        Assert.That(CallTiming.MovePause(skill), Is.EqualTo(TimeSpan.FromMilliseconds(milliseconds)));

    [Test]
    public void PlannedSpeech_IsShortOfTheRecordingsAtTheNormalPace() =>
        Assert.That(CallTiming.PlannedSpeech(3, SkillLevel.Beginner), Is.EqualTo(TimeSpan.FromMilliseconds(1500)));
}
