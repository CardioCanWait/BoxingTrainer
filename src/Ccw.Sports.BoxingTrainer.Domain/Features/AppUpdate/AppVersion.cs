namespace Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

/// <summary>
/// The store version of the app, <c>MAJOR.MINOR.PATCH</c> (for example <c>1.30.18116</c>), as the user sees it in the store listing and as the release notes
/// service names its releases. Versions compare numerically part by part, so <c>1.9.0</c> is older than <c>1.10.0</c>. The update check
/// (<c>AppUpdateService</c>) compares the installed version with the versions the release notes service lists; text is turned into a value by
/// <c>PureAppVersion</c> in Primitives, so an unreadable version never becomes an <see cref="AppVersion"/>.
/// </summary>
public readonly record struct AppVersion(int Major, int Minor, int Patch) : IComparable<AppVersion>
{
    /// <inheritdoc />
    public int CompareTo(AppVersion other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0)
            return major;

        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }

    /// <summary>True when <paramref name="left"/> is an older version than <paramref name="right"/>.</summary>
    public static bool operator <(AppVersion left, AppVersion right) => left.CompareTo(right) < 0;

    /// <summary>True when <paramref name="left"/> is a newer version than <paramref name="right"/>.</summary>
    public static bool operator >(AppVersion left, AppVersion right) => left.CompareTo(right) > 0;

    /// <summary>True when <paramref name="left"/> is the same as or older than <paramref name="right"/>.</summary>
    public static bool operator <=(AppVersion left, AppVersion right) => left.CompareTo(right) <= 0;

    /// <summary>True when <paramref name="left"/> is the same as or newer than <paramref name="right"/>.</summary>
    public static bool operator >=(AppVersion left, AppVersion right) => left.CompareTo(right) >= 0;

    /// <summary>The version as <c>MAJOR.MINOR.PATCH</c>, the form used in the release notes service and shown to the user.</summary>
    public override string ToString() => $"{Major}.{Minor}.{Patch}";
}
