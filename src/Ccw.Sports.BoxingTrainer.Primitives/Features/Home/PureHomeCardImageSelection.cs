namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>Deterministically shuffles a supplied Home image pool by local date and selects unique images for one proposal set.</summary>
public static class PureHomeCardImageSelection
{
    /// <summary>Returns up to the requested count from a date-seeded permutation of the supplied image names.</summary>
    public static IReadOnlyList<string> Select(IReadOnlyList<string> imagePool, DateOnly localDate, int count)
    {
        ArgumentNullException.ThrowIfNull(imagePool);
        if (count < 0 || count > imagePool.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        if (imagePool.Distinct(StringComparer.Ordinal).Count() != imagePool.Count)
        {
            throw new ArgumentException("The image pool must contain unique names.", nameof(imagePool));
        }

        var images = imagePool.ToArray();
        var state = unchecked((uint)localDate.DayNumber) + 0x9E3779B9u;
        for (var index = images.Length - 1; index > 0; index--)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            var other = (int)(state % (uint)(index + 1));
            (images[index], images[other]) = (images[other], images[index]);
        }

        return images.Take(count).ToArray();
    }
}
