using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.History;

/// <summary>Checks that reconciling provisional workout history attempts every orphaned entry even when one cannot be written.</summary>
[TestFixture]
public sealed class WorkoutHistoryReconcileTests
{
    [Test]
    public async Task Reconcile_AttemptsEveryOrphanAndThrowsTheFirstStoreFailureAfterwards()
    {
        var first = Provisional("first");
        var second = Provisional("second");
        var store = Substitute.For<IWorkoutHistoryPort>();
        store.ListAsync(Arg.Any<CancellationToken>()).Returns([first, second]);
        store.AppendAsync(Arg.Is<WorkoutHistoryEntry>(entry => entry.Id == "first"), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new UserDataStoreException(UserDataStoreError.Unavailable, "disk full"));

        var service = new WorkoutHistoryService(store);

        Assert.ThrowsAsync<UserDataStoreException>(() => service.Handle(new ReconcileProvisionalWorkoutHistoryCommand(null, null)));
        await store.Received(1).AppendAsync(Arg.Is<WorkoutHistoryEntry>(entry => entry.Id == "second" && entry.IsFinalized), Arg.Any<CancellationToken>());
    }

    private static WorkoutHistoryEntry Provisional(string id) => new(
        id, DateTimeOffset.UnixEpoch.AddDays(1), CombatSport.Boxing, WorkoutObjective.Technique, TimeSpan.FromMinutes(1), WorkoutCompletionStatus.EndedEarly, isFinalized: false);
}
