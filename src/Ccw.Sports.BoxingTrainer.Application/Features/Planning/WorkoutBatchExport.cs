using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Planning;

/// <summary>One exported workout of a batch.</summary>
/// <param name="Id">Workout id.</param>
/// <param name="FileName">File name for the review document (<c>&lt;id&gt;.json</c>).</param>
/// <param name="Json">The review document.</param>
/// <param name="Total">Quality score total.</param>
/// <param name="IsValid">Whether validation found no errors.</param>
/// <param name="ErrorCount">Number of validation errors.</param>
/// <param name="WarningCount">Number of validation warnings.</param>
public sealed record WorkoutBatchItem(string Id, string FileName, string Json, double Total, bool IsValid, int ErrorCount, int WarningCount);

/// <summary>A workout of the batch that could not be planned (for example because it would exceed the duration cap).</summary>
/// <param name="Id">Workout id.</param>
/// <param name="Message">Why planning failed.</param>
public sealed record WorkoutBatchFailure(string Id, string Message);

/// <summary>The result of a batch export: the exported workouts, those that could not be planned, and the index document over both.</summary>
/// <param name="Items">Exported workouts in spec order.</param>
/// <param name="Failures">Workouts that could not be planned.</param>
/// <param name="IndexJson">The index document listing items and failures.</param>
public sealed record WorkoutBatchExport(ImmutableArray<WorkoutBatchItem> Items, ImmutableArray<WorkoutBatchFailure> Failures, string IndexJson);
