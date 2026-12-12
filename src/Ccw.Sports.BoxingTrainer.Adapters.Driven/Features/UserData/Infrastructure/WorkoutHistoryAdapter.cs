using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// <see cref="IWorkoutHistoryPort"/> over a single JSON file (<c>workout-history.json</c>) in the <see cref="UserDataStorageLocation"/>. The whole
/// log is rewritten atomically on every append; all session summaries are retained, while only the newest 100 entries retain their full plan snapshots.
/// Ordering, upsert and snapshot-retention rules come from <see cref="PureUserDataCollections"/>, the format from <see cref="PureWorkoutHistoryJson"/>.
/// Fully offline. Register as a singleton.
/// </summary>
public sealed class WorkoutHistoryAdapter(UserDataStorageLocation location) : IWorkoutHistoryPort
{
    /// <summary>File name of the history document.</summary>
    public const string FileName = "workout-history.json";

    private static readonly IReadOnlyList<WorkoutHistoryEntry> Empty = [];

    private readonly JsonDocumentFile _file = new(location.PathOf(FileName));

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkoutHistoryEntry>> ListAsync(CancellationToken cancellationToken = default) =>
        PureUserDataCollections.OrderHistory(await _file.ReadAsync(PureWorkoutHistoryJson.Deserialize, Empty, cancellationToken).ConfigureAwait(false));

    /// <inheritdoc />
    public Task AppendAsync(WorkoutHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return _file.UpdateAsync(
            PureWorkoutHistoryJson.Deserialize,
            Empty,
            current => PureWorkoutHistoryJson.Serialize(PureUserDataCollections.LimitHistoryPlanSnapshots(PureUserDataCollections.UpsertHistory(current, entry))),
            cancellationToken);
    }
}
