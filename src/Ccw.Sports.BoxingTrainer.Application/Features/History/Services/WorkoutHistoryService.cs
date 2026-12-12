using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Services;

/// <summary>
/// The app's way of keeping and reading the training history that feedback, recommendations and the home screen build on. Recording is idempotent
/// per entry id; listing is newest first with an optional cap. Storage problems (<see cref="UserDataStoreException"/>) propagate to the caller.
/// Persistence is the <see cref="IWorkoutHistoryPort"/>.
/// </summary>
public sealed class WorkoutHistoryService(IWorkoutHistoryPort store)
{
    /// <summary>Adds the session to the history (or replaces the entry with the same id).</summary>
    /// <exception cref="UserDataStoreException">The history cannot be stored.</exception>
    public Task Handle(RecordWorkoutCommand command, CancellationToken ct = default) =>
        store.AppendAsync(command.Entry, ct);

    /// <summary>Finalizes interrupted provisional entries so a restarted workout appears in history; a currently running session remains provisional.</summary>
    /// <exception cref="UserDataStoreException">The history cannot be read or updated.</exception>
    public async Task Handle(ReconcileProvisionalWorkoutHistoryCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var activeEntryId = command.WorkoutIsRunning ? command.Checkpoint?.HistoryEntryId : null;
        var entries = await store.ListAsync(ct).ConfigureAwait(false);
        foreach (var entry in entries.Where(entry => !entry.IsFinalized && entry.Id != activeEntryId))
        {
            var checkpointMatches = !command.WorkoutIsRunning && command.Checkpoint?.HistoryEntryId == entry.Id;
            var checkpoint = checkpointMatches ? command.Checkpoint : null;
            var finalized = new WorkoutHistoryEntry(
                entry.Id,
                checkpoint?.SavedAt ?? entry.CompletedAt,
                entry.Sport,
                entry.Objective,
                checkpoint is not null && checkpoint.TrainingElapsed > TimeSpan.Zero ? checkpoint.TrainingElapsed : entry.Duration,
                WorkoutCompletionStatus.EndedEarly,
                checkpoint?.PaceAdjustments ?? entry.PaceAdjustments,
                entry.WorkoutPlanId,
                checkpoint?.PacePercent ?? entry.FinalPacePercent,
                entry.Plan,
                entry.UnreadablePlanJson,
                isFinalized: true);
            await store.AppendAsync(finalized, ct).ConfigureAwait(false);
        }
    }

    /// <summary>Returns finalized sessions newest first by default, filtering provisional entries before applying the optional limit.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The limit is negative.</exception>
    /// <exception cref="UserDataStoreException">The history cannot be read.</exception>
    public async Task<IReadOnlyList<WorkoutHistoryEntry>> Handle(GetWorkoutHistoryQuery query, CancellationToken ct = default)
    {
        if (query.Limit is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(query), "The limit must not be negative.");
        }

        var all = await store.ListAsync(ct).ConfigureAwait(false);
        var visible = query.IncludeProvisional ? all : all.Where(entry => entry.IsFinalized).ToList();
        return query.Limit is { } limit && limit < visible.Count ? visible.Take(limit).ToList() : visible;
    }
}
