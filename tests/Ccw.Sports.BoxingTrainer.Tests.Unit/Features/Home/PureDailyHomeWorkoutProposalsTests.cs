using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Home;

/// <summary>Verifies daily Home proposal selection is stable, eligible, diverse when possible, and complete when only repeated objectives remain.</summary>
[TestFixture]
public sealed class PureDailyHomeWorkoutProposalsTests
{
    private static readonly CombatSport[] Sports = [CombatSport.Boxing, CombatSport.MuayThai];

    [Test]
    public void Select_IsStableWithinADayAndChangesTheRotationOnAnotherDay()
    {
        var candidates = Candidates();
        var firstDate = new DateOnly(2026, 12, 7);

        var first = PureDailyHomeWorkoutProposals.Select(candidates, Sports, firstDate);
        var repeated = PureDailyHomeWorkoutProposals.Select(candidates, Sports, firstDate);
        var nextDay = PureDailyHomeWorkoutProposals.Select(candidates, Sports, firstDate.AddDays(1));

        Assert.That(repeated, Is.EqualTo(first));
        Assert.That(nextDay.Select(candidate => candidate.Id), Is.Not.EqualTo(first.Select(candidate => candidate.Id)));
    }

    [Test]
    public void Select_OnlyReturnsSelectedSportsAndLeavesFourUniqueFocusCardsAfterTheFeaturedPlan()
    {
        var candidates = Candidates().Append(Candidate("kickboxing-template", CombatSport.Kickboxing, WorkoutObjective.SpeedAndPower, HomeWorkoutProposalSource.Template));

        var selected = PureDailyHomeWorkoutProposals.Select(candidates.ToArray(), Sports, new DateOnly(2026, 12, 7));

        Assert.That(selected, Has.Count.EqualTo(PureDailyHomeWorkoutProposals.ProposalCount));
        Assert.That(selected.All(candidate => Sports.Contains(candidate.Sport)), Is.True);
        Assert.That(selected.Select(candidate => candidate.Source).Distinct().ToArray(), Is.EquivalentTo(new[] { HomeWorkoutProposalSource.Curated, HomeWorkoutProposalSource.Template }));
        Assert.That(selected.Select(candidate => candidate.Id).Distinct().Count(), Is.EqualTo(selected.Count));
        Assert.That(selected.Count(candidate => candidate.Objective == selected[0].Objective), Is.EqualTo(2), "the featured workout repeats one focus also shown in its goal card");
        Assert.That(selected.Skip(1).Select(candidate => candidate.Objective).Distinct(), Is.EquivalentTo(WorkoutFocusCatalog.All));
    }

    [Test]
    public void Select_FallsBackToRepeatedObjectivesToFillTheAvailableProposalSlots()
    {
        var candidates = Enumerable.Range(0, 7)
            .Select(index => Candidate($"boxing-{index}", CombatSport.Boxing, WorkoutObjective.Technique, HomeWorkoutProposalSource.Curated))
            .ToArray();

        var selected = PureDailyHomeWorkoutProposals.Select(candidates, [CombatSport.Boxing], new DateOnly(2026, 12, 7));

        Assert.That(selected, Has.Count.EqualTo(PureDailyHomeWorkoutProposals.ProposalCount));
        Assert.That(selected.Select(candidate => candidate.Id).Distinct().Count(), Is.EqualTo(PureDailyHomeWorkoutProposals.ProposalCount));
        Assert.That(selected.Select(candidate => candidate.Objective).Distinct().Count(), Is.EqualTo(1));
    }

    private static HomeWorkoutProposalCandidate[] Candidates() =>
    [
        Candidate("boxing-curated-technique", CombatSport.Boxing, WorkoutObjective.Technique, HomeWorkoutProposalSource.Curated),
        Candidate("boxing-curated-power", CombatSport.Boxing, WorkoutObjective.SpeedAndPower, HomeWorkoutProposalSource.Curated),
        Candidate("boxing-template-coordination", CombatSport.Boxing, WorkoutObjective.Technique, HomeWorkoutProposalSource.Template),
        Candidate("boxing-template-aerobic", CombatSport.Boxing, WorkoutObjective.AerobicConditioning, HomeWorkoutProposalSource.Template),
        Candidate("boxing-curated-hiit", CombatSport.Boxing, WorkoutObjective.HighIntensityIntervalTraining, HomeWorkoutProposalSource.Curated),
        Candidate("muaythai-curated-technique", CombatSport.MuayThai, WorkoutObjective.Technique, HomeWorkoutProposalSource.Curated),
        Candidate("muaythai-curated-power", CombatSport.MuayThai, WorkoutObjective.SpeedAndPower, HomeWorkoutProposalSource.Curated),
        Candidate("muaythai-template-coordination", CombatSport.MuayThai, WorkoutObjective.Technique, HomeWorkoutProposalSource.Template),
        Candidate("muaythai-template-aerobic", CombatSport.MuayThai, WorkoutObjective.AerobicConditioning, HomeWorkoutProposalSource.Template),
        Candidate("muaythai-curated-hiit", CombatSport.MuayThai, WorkoutObjective.HighIntensityIntervalTraining, HomeWorkoutProposalSource.Curated),
    ];

    private static HomeWorkoutProposalCandidate Candidate(string id, CombatSport sport, WorkoutObjective objective, HomeWorkoutProposalSource source) =>
        new(id, sport, objective, source, source == HomeWorkoutProposalSource.Template ? "power-rounds" : null);
}
