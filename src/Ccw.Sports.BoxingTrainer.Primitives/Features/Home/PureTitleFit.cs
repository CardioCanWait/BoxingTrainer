namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>
/// Sizes a large title that wraps over several lines so that no word has to be broken: the title keeps its largest size while its widest word fits the line, and
/// shrinks just enough otherwise, but not below a smallest readable size. The head measures the words returned by <see cref="Words"/> at the largest size and asks
/// <see cref="FontSize"/> which size to draw with.
/// </summary>
public static class PureTitleFit
{
    /// <summary>The pieces of <paramref name="title"/> that must each stay on one line: it is split at spaces and after hyphens.</summary>
    public static IReadOnlyList<string> Words(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return title.Replace("-", "- ", StringComparison.Ordinal).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// The font size to draw with, given the width of the widest word measured at <paramref name="largest"/> and the width of a line. Returns
    /// <paramref name="largest"/> while either width is not known yet.
    /// </summary>
    public static double FontSize(double largest, double smallest, double widestWordWidth, double availableWidth)
    {
        if (widestWordWidth <= 0 || availableWidth <= 0 || widestWordWidth <= availableWidth)
        {
            return largest;
        }

        return Math.Max(smallest, Math.Floor(largest * availableWidth / widestWordWidth));
    }
}
