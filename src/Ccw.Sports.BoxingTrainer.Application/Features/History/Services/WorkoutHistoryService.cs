using Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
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

    /// <summary>Returns the recorded sessions, newest first, at most <see cref="GetWorkoutHistoryQuery.Limit"/> of them.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The limit is negative.</exception>
    /// <exception cref="UserDataStoreException">The history cannot be read.</exception>
    public async Task<IReadOnlyList<WorkoutHistoryEntry>> Handle(GetWorkoutHistoryQuery query, CancellationToken ct = default)
    {
        if (query.Limit is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(query), "The limit must not be negative.");
        }

        var all = await store.ListAsync(ct).ConfigureAwait(false);
        return query.Limit is { } limit && limit < all.Count ? all.Take(limit).ToList() : all;
    }
}
