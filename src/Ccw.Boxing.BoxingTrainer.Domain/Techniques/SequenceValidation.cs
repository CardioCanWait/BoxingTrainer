using System.Collections.Immutable;

namespace Ccw.Boxing.BoxingTrainer.Domain.Techniques;

/// <summary>What is wrong with one position of a technique sequence.</summary>
public enum SequenceIssueKind
{
    /// <summary>The id is not in the catalogue.</summary>
    UnknownTechnique = 1,

    /// <summary>The technique exists but is illegal under the ruleset or introduced above the matrix skill level.</summary>
    NotAvailable = 2,

    /// <summary>The transition from the previous technique violates a <see cref="TransitionRule"/>.</summary>
    InvalidTransition = 3,
}

/// <summary>A problem found at one index of a validated sequence.</summary>
/// <param name="Index">Zero-based position of the offending technique.</param>
/// <param name="TechniqueId">The technique id at that position.</param>
/// <param name="Kind">The kind of problem.</param>
/// <param name="Rule">The violated rule when <paramref name="Kind"/> is <see cref="SequenceIssueKind.InvalidTransition"/>.</param>
public sealed record SequenceIssue(int Index, string TechniqueId, SequenceIssueKind Kind, TransitionRule? Rule = null);

/// <summary>Result of <see cref="SequenceValidator.Validate"/>: all issues found and the stance orientation reached.</summary>
public sealed class SequenceValidationResult
{
    internal SequenceValidationResult(ImmutableArray<SequenceIssue> issues, StanceOrientation finalOrientation)
    {
        Issues = issues;
        FinalOrientation = finalOrientation;
    }

    /// <summary>Every problem found, in sequence order; empty when valid.</summary>
    public ImmutableArray<SequenceIssue> Issues { get; }

    /// <summary>Whether the sequence has no issues.</summary>
    public bool IsValid => Issues.IsEmpty;

    /// <summary>Relative stance at the end of the sequence (explicit stance changes flip it; temporary switches do not).</summary>
    public StanceOrientation FinalOrientation { get; }
}

/// <summary>
/// Validates whole technique sequences against a <see cref="TransitionMatrix"/>: every id must be available and every
/// adjacent pair must be a valid transition. All issues are reported rather than only the first. Also tracks the
/// relative stance: <see cref="StanceEffect.Changes"/> techniques flip the orientation, while
/// <see cref="StanceEffect.Temporary"/> ones (switch kick) leave it unchanged, matching the product rule that switch
/// kicks are not stance changes. Stateless and deterministic.
/// </summary>
public sealed class SequenceValidator
{
    private readonly TransitionMatrix _matrix;

    /// <summary>Creates a validator over the given matrix.</summary>
    public SequenceValidator(TransitionMatrix matrix)
    {
        _matrix = matrix ?? throw new ArgumentNullException(nameof(matrix));
    }

    /// <summary>Validates <paramref name="techniqueIds"/> as one continuous sequence.</summary>
    public SequenceValidationResult Validate(IEnumerable<string> techniqueIds, TechniqueCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(techniqueIds);
        ArgumentNullException.ThrowIfNull(catalog);

        var issues = ImmutableArray.CreateBuilder<SequenceIssue>();
        var orientation = StanceOrientation.Original;
        TechniqueDefinition? previous = null;
        var index = 0;
        foreach (var id in techniqueIds)
        {
            if (!catalog.TryGet(id, out _))
            {
                issues.Add(new SequenceIssue(index, id ?? string.Empty, SequenceIssueKind.UnknownTechnique));
                previous = null;
            }
            else if (!_matrix.Contains(id))
            {
                issues.Add(new SequenceIssue(index, id!, SequenceIssueKind.NotAvailable));
                previous = null;
            }
            else
            {
                var current = _matrix.Get(id!);
                if (previous is not null)
                {
                    var verdict = TransitionRules.Evaluate(previous, current);
                    if (!verdict.IsValid)
                    {
                        issues.Add(new SequenceIssue(index, current.Id, SequenceIssueKind.InvalidTransition, verdict.Violation));
                    }
                }

                if (current.StanceEffect == StanceEffect.Changes)
                {
                    orientation = orientation == StanceOrientation.Original ? StanceOrientation.Switched : StanceOrientation.Original;
                }

                previous = current;
            }

            index++;
        }

        return new SequenceValidationResult(issues.ToImmutable(), orientation);
    }
}
