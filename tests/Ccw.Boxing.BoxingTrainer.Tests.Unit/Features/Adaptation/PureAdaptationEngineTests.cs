using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Adaptation;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

[TestFixture]
public sealed class PureAdaptationEngineTests
{
    private static readonly AdaptationProfile Mid = new(intensity: 5, pacePercent: 100, complexity: 5);

    private static WorkoutFeedback Feedback(
        int exertion = 7,
        PacingFeedback pacing = PacingFeedback.Right,
        DifficultyFeedback difficulty = DifficultyFeedback.Right,
        string id = "h1") =>
        new(id, exertion, pacing, difficulty);

    private static AdaptationOutcome Apply(AdaptationProfile profile, WorkoutFeedback feedback, WorkoutCompletionStatus status = WorkoutCompletionStatus.Completed) =>
        PureAdaptationEngine.Apply(profile, feedback, status);

        [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    public void Exertion_inside_target_band_changes_nothing(int exertion)
    {
        var outcome = Apply(Mid, Feedback(exertion));

        Assert.That(outcome.IntensityChange, Is.EqualTo(0));
        Assert.That(outcome.Profile.Intensity, Is.EqualTo(5));
    }

        [TestCase(5, 0.33)]
    [TestCase(4, 0.5)]
    [TestCase(1, 0.5)]
    public void Low_exertion_raises_intensity_up_to_the_cap(int exertion, double expected)
    {
        var outcome = Apply(Mid, Feedback(exertion));

        Assert.That(outcome.IntensityChange, Is.EqualTo(expected).Within(0.005));
        Assert.That(outcome.Profile.LastIntensityDirection, Is.EqualTo(AdaptationDirection.Raise));
    }

        [TestCase(9, -0.33)]
    [TestCase(10, -0.5)]
    public void High_exertion_lowers_intensity(int exertion, double expected)
    {
        var outcome = Apply(Mid, Feedback(exertion));

        Assert.That(outcome.IntensityChange, Is.EqualTo(expected).Within(0.005));
        Assert.That(outcome.Profile.LastIntensityDirection, Is.EqualTo(AdaptationDirection.Lower));
    }

    [Test]
    public void Even_the_most_extreme_answers_move_each_dial_by_at_most_its_cap()
    {
        var up = Apply(Mid, Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple));
        var down = Apply(Mid, Feedback(10, PacingFeedback.TooFast, DifficultyFeedback.TooComplex));

        Assert.That(up.IntensityChange, Is.EqualTo(PureAdaptationEngine.MaxLevelStep));
        Assert.That(up.PaceChange, Is.EqualTo(PureAdaptationEngine.MaxPaceStep));
        Assert.That(up.ComplexityChange, Is.EqualTo(PureAdaptationEngine.MaxLevelStep));
        Assert.That(down.IntensityChange, Is.EqualTo(-PureAdaptationEngine.MaxLevelStep));
        Assert.That(down.PaceChange, Is.EqualTo(-PureAdaptationEngine.MaxPaceStep));
        Assert.That(down.ComplexityChange, Is.EqualTo(-PureAdaptationEngine.MaxLevelStep));
    }

    [Test]
    public void Dials_are_adapted_independently()
    {
        var pacingOnly = Apply(Mid, Feedback(pacing: PacingFeedback.TooFast));
        var difficultyOnly = Apply(Mid, Feedback(difficulty: DifficultyFeedback.TooComplex));
        var exertionOnly = Apply(Mid, Feedback(exertion: 10));

        Assert.That((pacingOnly.IntensityChange, pacingOnly.PaceChange, pacingOnly.ComplexityChange), Is.EqualTo((0, -5, 0)));
        Assert.That((difficultyOnly.IntensityChange, difficultyOnly.PaceChange, difficultyOnly.ComplexityChange), Is.EqualTo((0, 0, -0.5)));
        Assert.That((exertionOnly.IntensityChange, exertionOnly.PaceChange, exertionOnly.ComplexityChange), Is.EqualTo((-0.5, 0, 0)));
    }

    [Test]
    public void Contradicting_answers_move_dials_in_opposite_directions_in_the_same_session()
    {
        var outcome = Apply(Mid, Feedback(exertion: 2, pacing: PacingFeedback.TooFast, difficulty: DifficultyFeedback.TooComplex));

        Assert.That(outcome.IntensityChange, Is.GreaterThan(0));
        Assert.That(outcome.PaceChange, Is.LessThan(0));
        Assert.That(outcome.ComplexityChange, Is.LessThan(0));
    }

    [Test]
    public void A_push_reversing_the_previous_one_is_halved()
    {
        var raised = Apply(Mid, Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, "h1")).Profile;

        var reversed = Apply(raised, Feedback(10, PacingFeedback.TooFast, DifficultyFeedback.TooComplex, "h2"));

        Assert.That(reversed.IntensityChange, Is.EqualTo(-0.25));
        Assert.That(reversed.PaceChange, Is.EqualTo(-2.5));
        Assert.That(reversed.ComplexityChange, Is.EqualTo(-0.25));
    }

    [Test]
    public void Repeating_a_push_in_the_same_direction_is_not_amplified()
    {
        var first = Apply(Mid, Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, "h1")).Profile;

        var second = Apply(first, Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, "h2"));

        Assert.That(second.IntensityChange, Is.EqualTo(0.5));
        Assert.That(second.PaceChange, Is.EqualTo(5));
        Assert.That(second.ComplexityChange, Is.EqualTo(0.5));
    }

    [Test]
    public void A_neutral_session_resets_the_damping_memory()
    {
        var raised = Apply(Mid, Feedback(1, id: "h1")).Profile;
        var neutral = Apply(raised, Feedback(7, id: "h2")).Profile;

        var lowered = Apply(neutral, Feedback(10, id: "h3"));

        Assert.That(neutral.LastIntensityDirection, Is.EqualTo(AdaptationDirection.Hold));
        Assert.That(lowered.IntensityChange, Is.EqualTo(-0.5));
    }

    [Test]
    public void Ten_maximal_sessions_in_a_row_stay_inside_the_ranges_and_step_by_step()
    {
        var profile = Mid;
        for (var i = 0; i < 40; i++)
        {
            var before = profile;
            profile = Apply(profile, Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, $"h{i}")).Profile;

            Assert.That(profile.Intensity - before.Intensity, Is.InRange(0, PureAdaptationEngine.MaxLevelStep));
        }

        Assert.That(profile.Intensity, Is.EqualTo(AdaptationProfile.MaxLevel));
        Assert.That(profile.PacePercent, Is.EqualTo(AdaptationProfile.MaxPacePercent));
        Assert.That(profile.Complexity, Is.EqualTo(AdaptationProfile.MaxLevel));
    }

    [Test]
    public void Dials_never_drop_below_their_minimum()
    {
        var profile = new AdaptationProfile(1, 70, 1);

        var outcome = Apply(profile, Feedback(10, PacingFeedback.TooFast, DifficultyFeedback.TooComplex));

        Assert.That(outcome.Profile.Intensity, Is.EqualTo(profile.Intensity));
        Assert.That(outcome.Profile.PacePercent, Is.EqualTo(profile.PacePercent));
        Assert.That(outcome.Profile.Complexity, Is.EqualTo(profile.Complexity));
        Assert.That((outcome.IntensityChange, outcome.PaceChange, outcome.ComplexityChange), Is.EqualTo((0, 0, 0)));
    }

    [Test]
    public void An_early_ended_session_never_raises_a_dial()
    {
        var outcome = Apply(Mid, Feedback(2, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple), WorkoutCompletionStatus.EndedEarly);

        Assert.That((outcome.IntensityChange, outcome.PaceChange, outcome.ComplexityChange), Is.EqualTo((0, 0, 0)));
        Assert.That(outcome.Profile.LastIntensityDirection, Is.EqualTo(AdaptationDirection.Hold));
    }

    [Test]
    public void An_early_ended_session_can_still_lower_dials()
    {
        var outcome = Apply(Mid, Feedback(10, PacingFeedback.TooFast, DifficultyFeedback.TooComplex), WorkoutCompletionStatus.EndedEarly);

        Assert.That((outcome.IntensityChange, outcome.PaceChange, outcome.ComplexityChange), Is.EqualTo((-0.5, -5, -0.5)));
    }

    [Test]
    public void Applying_records_the_session_and_counts_it()
    {
        var outcome = Apply(Mid, Feedback(id: "session-7"));

        Assert.That(outcome.Profile.HasApplied("session-7"), Is.True);
        Assert.That(outcome.Profile.FeedbackCount, Is.EqualTo(1));
    }

    [Test]
    public void Submitting_the_same_session_twice_changes_nothing_the_second_time()
    {
        var feedback = Feedback(1, PacingFeedback.TooSlow, DifficultyFeedback.TooSimple, "h1");
        var once = Apply(Mid, feedback).Profile;

        var twice = Apply(once, feedback);

        Assert.That(twice.Profile, Is.EqualTo(once));
        Assert.That(twice.IntensityChange, Is.EqualTo(0));
    }

    [Test]
    public void Resubmitting_an_older_session_after_a_newer_one_changes_nothing()
    {
        var first = Feedback(1, id: "h1");
        var afterFirst = Apply(Mid, first).Profile;
        var afterSecond = Apply(afterFirst, Feedback(10, id: "h2")).Profile;

        var again = Apply(afterSecond, first);

        Assert.That(again.Profile, Is.EqualTo(afterSecond));
        Assert.That(again.IntensityChange, Is.EqualTo(0));
    }

    [Test]
    public void Undefined_completion_status_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Apply(Mid, Feedback(1), (WorkoutCompletionStatus)99));

    [Test]
    public void Engine_is_deterministic()
    {
        var feedback = Feedback(3, PacingFeedback.TooFast, DifficultyFeedback.TooSimple);

        Assert.That(Apply(Mid, feedback), Is.EqualTo(Apply(Mid, feedback)));
    }

    [Test]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => PureAdaptationEngine.Apply(null!, Feedback(), WorkoutCompletionStatus.Completed));
        Assert.Throws<ArgumentNullException>(() => PureAdaptationEngine.Apply(Mid, null!, WorkoutCompletionStatus.Completed));
    }
}
