using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.History.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Asserts persisted history and screen results for interrupted workout recovery tests.</summary>
internal static class WorkoutRecoveryHistoryAssertions
{
    public static async Task AssertCheckpointHistoryFinalizedAsync(ExecutionTestRig rig, WorkoutCheckpoint checkpoint)
    {
        var id = checkpoint.HistoryEntryId ?? throw new InvalidOperationException("Expected the checkpoint to identify its history entry.");
        var ended = (await new WorkoutHistoryService(rig.History).Handle(new GetWorkoutHistoryQuery()))
            .Single(entry => entry.Id == id);
        var duration = checkpoint.TrainingElapsed > TimeSpan.Zero ? checkpoint.TrainingElapsed : TimeSpan.FromMilliseconds(1);
        Assert.That((ended.IsFinalized, ended.Status, ended.CompletedAt, ended.Duration),
            Is.EqualTo((true, WorkoutCompletionStatus.EndedEarly, checkpoint.SavedAt, duration)));
    }

    public static async Task AssertHistoryShowsInterruptedSnapshotAsync(ExecutionTestRig rig, ActiveWorkoutCoordinator execution,
        WorkoutCheckpoint? expectedCheckpoint, WorkoutPlan expectedPlan)
    {
        var history = new HistoryViewModel(new WorkoutHistoryService(rig.History),
            new FavoriteWorkoutsService(new InMemoryFavoriteWorkoutsPort(), rig.Clock), new WorkoutTexts(), execution,
            Substitute.For<IAppLogger>());
        await history.LoadCommand.ExecuteAsync(null);

        var row = history.Rows.Single();
        Assert.That(row.Plan, Is.EqualTo(expectedPlan));
        Assert.That(row.CanToggleFavorite, Is.True);
        Assert.That(history.IsEmpty, Is.False);
        Assert.That(await execution.PendingCheckpointAsync(CancellationToken.None), Is.EqualTo(expectedCheckpoint));
    }

    public static async Task AssertSavedHistorySurvivesCheckpointReadFailureAsync(ExecutionTestRig rig, ActiveWorkoutCoordinator execution,
        WorkoutPlan expectedPlan)
    {
        var entry = new WorkoutHistoryEntry("saved-before-checkpoint-failure", rig.Clock.GetUtcNow(), expectedPlan.Sport,
            expectedPlan.Objective, TimeSpan.FromMinutes(1), WorkoutCompletionStatus.EndedEarly,
            workoutPlanId: expectedPlan.Id, plan: expectedPlan);
        await rig.History.AppendAsync(entry);
        rig.Checkpoints.LoadFailing = true;

        var history = CreateHistoryViewModel(rig, execution, new InMemoryFavoriteWorkoutsPort());
        await history.LoadCommand.ExecuteAsync(null);

        Assert.That(history.Rows.Select(row => row.Plan), Is.EqualTo(new[] { expectedPlan }));
        Assert.That(history.HasFailed, Is.False);
    }

    public static async Task AssertRepeatedPlanStarsStaySynchronizedAsync(ExecutionTestRig rig, ActiveWorkoutCoordinator execution,
        WorkoutPlan plan)
    {
        foreach (var id in new[] { "repeat-1", "repeat-2" })
        {
            await rig.History.AppendAsync(new WorkoutHistoryEntry(id, rig.Clock.GetUtcNow(), plan.Sport, plan.Objective,
                TimeSpan.FromMinutes(1), WorkoutCompletionStatus.Completed, workoutPlanId: plan.Id, plan: plan));
        }

        var history = CreateHistoryViewModel(rig, execution, new InMemoryFavoriteWorkoutsPort());
        await history.LoadCommand.ExecuteAsync(null);
        await history.ToggleFavoriteCommand.ExecuteAsync(history.Rows[0]);
        Assert.That(history.Rows.Select(row => row.FavoriteId).Distinct(), Is.EqualTo(new[] { history.Rows[0].FavoriteId }));
        Assert.That(history.Rows.All(row => row.FavoriteId is not null), Is.True);

        await history.ToggleFavoriteCommand.ExecuteAsync(history.Rows[0]);
        Assert.That(history.Rows.All(row => row.FavoriteId is null), Is.True);
    }

    public static async Task AssertLiveWorkoutRemainsProvisionalAsync(ExecutionTestRig rig, ActiveWorkoutCoordinator execution,
        WorkoutPlan plan)
    {
        using var cts = new CancellationTokenSource();
        var running = rig.Engine.Handle(new StartWorkoutCommand(plan), cts.Token);
        await rig.Pump(TimeSpan.FromMilliseconds(100));
        Assert.That(await execution.PendingCheckpointAsync(CancellationToken.None), Is.Null,
            "the session is still in the get-ready lead-in before checkpointing begins");
        var activeEntryId = execution.ActiveHistoryEntryId
            ?? throw new InvalidOperationException("Expected the running plan to expose its history entry id.");

        var history = CreateHistoryViewModel(rig, execution, new InMemoryFavoriteWorkoutsPort());
        await history.LoadCommand.ExecuteAsync(null);
        var stored = (await rig.History.ListAsync()).Single(entry => entry.Id == activeEntryId);

        Assert.That(stored.IsFinalized, Is.False);
        await cts.CancelAsync();
        await rig.PumpUntilDone(running, TimeSpan.FromMinutes(5));
    }

    public static async Task AssertRecoveryUsesStartedSnapshotAsync(ExecutionTestRig rig, ActiveWorkoutViewModel viewModel,
        WorkoutLaunchService launcher, IAlertDisplay alerts, WorkoutPlan plan)
    {
        var checkpoint = await InterruptAsync(rig, plan);
        var refreshed = new WorkoutPlan(plan.Id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode,
            plan.Intensity, [WorkoutPlanFixtures.Round("new-r", 6, 0, WorkoutPlanFixtures.Drill("new-d", DrillExecutionMode.Conditioning, 6))]);
        alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        launcher.Prepare(refreshed);

        var load = viewModel.LoadCommand.ExecuteAsync(null);
        await rig.Pump(TimeSpan.FromMilliseconds(500));
        var saved = (await rig.History.ListAsync()).Single(entry => entry.Id == checkpoint.HistoryEntryId);

        Assert.That(saved.Plan, Is.EqualTo(plan));
        viewModel.PauseOrResumeCommand.Execute(null);
        await rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), TimeSpan.FromMinutes(5));
    }

    private static async Task<WorkoutCheckpoint> InterruptAsync(ExecutionTestRig rig, WorkoutPlan plan)
    {
        using var cts = new CancellationTokenSource();
        var interrupted = rig.Engine.Handle(new StartWorkoutCommand(plan), cts.Token);
        await rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        await rig.PumpUntilDone(interrupted, TimeSpan.FromMinutes(5));
        return await rig.Recovery.Handle(new GetPendingCheckpointQuery())
            ?? throw new InvalidOperationException("Expected the interrupted workout checkpoint to exist.");
    }

    private static HistoryViewModel CreateHistoryViewModel(ExecutionTestRig rig, ActiveWorkoutCoordinator execution,
        InMemoryFavoriteWorkoutsPort favorites) =>
        new(new WorkoutHistoryService(rig.History), new FavoriteWorkoutsService(favorites, rig.Clock), new WorkoutTexts(), execution,
            Substitute.For<IAppLogger>());
}
