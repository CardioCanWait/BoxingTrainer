using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Internal helpers that give list-holding plan records snapshot semantics and structural equality.</summary>
internal static class ImmutableLists
{
    /// <summary>Copies <paramref name="source"/> into an immutable array, rejecting null, empty (when required) and null-element input.</summary>
    public static ImmutableArray<T> Snapshot<T>(IEnumerable<T>? source, string name, bool requireNonEmpty) where T : class
    {
        if (source is null)
        {
            throw new DomainValidationException($"{name} must not be null.");
        }

        var array = source.ToImmutableArray();
        if (requireNonEmpty && array.IsEmpty)
        {
            throw new DomainValidationException($"{name} must contain at least one item.");
        }

        if (array.Any(item => item is null))
        {
            throw new DomainValidationException($"{name} must not contain null items.");
        }

        return array;
    }

    public static bool SequenceEqual<T>(ImmutableArray<T> left, ImmutableArray<T> right) =>
        left.AsSpan().SequenceEqual(right.AsSpan());

    public static int Hash<T>(ImmutableArray<T> items)
    {
        var hash = new HashCode();
        foreach (var item in items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}
