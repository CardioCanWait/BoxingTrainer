using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class PureAdaptationEngineTests
{
    private static WorkoutFeedback Feedback(PacingFeedback pacing = PacingFeedback.Right, DifficultyFeedback difficulty = DifficultyFeedback.Right, string id = "h1") =>
        new(id, pacing, difficulty);

    [TestCase(PacingFeedback.TooFast, 90)]
    [TestCase(PacingFeedback.Right, 100)]
    [TestCase(PacingFeedback.TooSlow, 110)]
    public void Without_a_pace_change_in_the_workout_the_pace_answer_moves_the_stored_pace_by_a_tenth(PacingFeedback pacing, int expected) =>
        Assert.That(PureAdaptationEngine.Apply(AdaptationProfile.Starter, Feedback(pacing), 100).Profile.PacePercent, Is.EqualTo(expected));

    [TestCase(PacingFeedback.TooFast, 130)]
    [TestCase(PacingFeedback.Right, 140)]
    [TestCase(PacingFeedback.TooSlow, 150)]
    public void The_pace_the_workout_finished_with_is_the_starting_point(PacingFeedback pacing, int expected)
    {
        var outcome = PureAdaptationEngine.Apply(new AdaptationProfile(90, 0), Feedback(pacing), 140);

        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(expected));
        Assert.That(outcome.PaceChange, Is.EqualTo(expected - 140));
    }

    [Test]
    public void With_an_unknown_finishing_pace_the_stored_pace_is_the_starting_point() =>
        Assert.That(PureAdaptationEngine.Apply(new AdaptationProfile(90, 0), Feedback(PacingFeedback.TooSlow), null).Profile.PacePercent, Is.EqualTo(100));

    [Test]
    public void The_pace_never_drops_below_the_slowest_pace()
    {
        var outcome = PureAdaptationEngine.Apply(AdaptationProfile.Starter, Feedback(PacingFeedback.TooFast), AdaptationProfile.MinPacePercent);

        Assert.That((outcome.Profile.PacePercent, outcome.PaceChange), Is.EqualTo((AdaptationProfile.MinPacePercent, 0)));
    }

    [TestCase(0, DifficultyFeedback.TooSimple, 1)]
    [TestCase(0, DifficultyFeedback.TooComplex, -1)]
    [TestCase(0, DifficultyFeedback.Right, 0)]
    [TestCase(1, DifficultyFeedback.TooSimple, 1)]
    [TestCase(1, DifficultyFeedback.TooComplex, 0)]
    [TestCase(-1, DifficultyFeedback.TooComplex, -1)]
    [TestCase(-1, DifficultyFeedback.TooSimple, 0)]
    public void The_combination_answer_moves_the_length_step_within_one_punch(int stored, DifficultyFeedback answer, int expected)
    {
        var outcome = PureAdaptationEngine.Apply(new AdaptationProfile(100, stored), Feedback(difficulty: answer), 100);

        Assert.That(outcome.Profile.ComboLengthStep, Is.EqualTo(expected));
        Assert.That(outcome.ComboLengthChange, Is.EqualTo(expected - stored));
    }

    [Test]
    public void Submitting_the_same_session_twice_changes_nothing_the_second_time()
    {
        var feedback = Feedback(PacingFeedback.TooSlow, DifficultyFeedback.TooSimple);
        var once = PureAdaptationEngine.Apply(AdaptationProfile.Starter, feedback, 100).Profile;

        var twice = PureAdaptationEngine.Apply(once, feedback, 100);

        Assert.That(twice.Profile, Is.EqualTo(once));
        Assert.That((twice.PaceChange, twice.ComboLengthChange), Is.EqualTo((0, 0)));
        Assert.That(once.HasApplied("h1"), Is.True);
    }

    [TestCase(100, 0, PacingFeedback.Right, DifficultyFeedback.Right, NextWorkoutChange.Same)]
    [TestCase(100, 0, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, NextWorkoutChange.Harder)]
    [TestCase(100, 0, PacingFeedback.Right, DifficultyFeedback.TooComplex, NextWorkoutChange.Easier)]
    [TestCase(100, 0, PacingFeedback.TooSlow, DifficultyFeedback.TooComplex, NextWorkoutChange.FasterWithSimplerCombinations)]
    [TestCase(100, 0, PacingFeedback.TooFast, DifficultyFeedback.TooSimple, NextWorkoutChange.SlowerWithMoreComplexCombinations)]
    [TestCase(20, -1, PacingFeedback.TooFast, DifficultyFeedback.TooComplex, NextWorkoutChange.Same)]
    public void The_change_is_described_by_what_actually_moves(int pace, int combo, PacingFeedback pacing, DifficultyFeedback difficulty, NextWorkoutChange expected) =>
        Assert.That(PureAdaptationEngine.Describe(new FeedbackBaseline(pace, combo), pacing, difficulty), Is.EqualTo(expected));

    [Test]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => PureAdaptationEngine.Apply(null!, Feedback(), 100));
        Assert.Throws<ArgumentNullException>(() => PureAdaptationEngine.Apply(AdaptationProfile.Starter, null!, 100));
    }
}
