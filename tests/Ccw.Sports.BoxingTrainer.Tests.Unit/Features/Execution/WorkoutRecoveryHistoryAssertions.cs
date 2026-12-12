using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.History.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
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
}
