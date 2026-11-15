using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Validation;

/// <summary>The outcome of validating one workout: every issue found, in a stable order. The workout is valid when it has no <see cref="WorkoutIssueSeverity.Error"/>.</summary>
public sealed class WorkoutValidationReport
{
    /// <summary>Creates a report from issues.</summary>
    public WorkoutValidationReport(IEnumerable<WorkoutValidationIssue> issues)
    {
        Issues = [.. issues ?? throw new ArgumentNullException(nameof(issues))];
    }

    /// <summary>Every issue found.</summary>
    public ImmutableArray<WorkoutValidationIssue> Issues { get; }

    /// <summary>Number of errors.</summary>
    public int ErrorCount => Issues.Count(i => i.Severity == WorkoutIssueSeverity.Error);

    /// <summary>Number of warnings.</summary>
    public int WarningCount => Issues.Count(i => i.Severity == WorkoutIssueSeverity.Warning);

    /// <summary>Whether the workout has no errors (warnings are allowed).</summary>
    public bool IsValid => ErrorCount == 0;
}
