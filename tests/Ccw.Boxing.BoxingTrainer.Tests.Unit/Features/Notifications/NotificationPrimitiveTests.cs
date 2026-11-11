using Ccw.Boxing.BoxingTrainer.Primitives.Features.Notifications;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Notifications;

/// <summary>Checks pure notification policies and keeps native background-task configuration aligned with shared identifiers.</summary>
[TestFixture]
public sealed class NotificationPrimitiveTests
{
    private static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Test]
    public void ForegroundThrottleAllowsFirstRunAndElapsedInterval()
    {
        Assert.That(PureNotificationForegroundThrottle.ShouldRun(null, Epoch), Is.True);
        Assert.That(PureNotificationForegroundThrottle.ShouldRun(Epoch, Epoch.AddMinutes(5)), Is.True);
        Assert.That(PureNotificationForegroundThrottle.ShouldRun(Epoch, Epoch.AddMinutes(4)), Is.False);
    }

    [Test]
    public void ForegroundThrottleAllowsRunWhenClockMovesBackwards() =>
        Assert.That(PureNotificationForegroundThrottle.ShouldRun(Epoch, Epoch.AddSeconds(-1)), Is.True);

    [Test]
    public void RouteNormalizationFallsBackToHomeForUnknownValues()
    {
        Assert.That(PureNotificationRoutes.Normalize(PureNotificationRoutes.Notifications), Is.EqualTo(PureNotificationRoutes.Notifications));
        Assert.That(PureNotificationRoutes.Normalize("unsupported"), Is.EqualTo(PureNotificationRoutes.Home));
        Assert.That(PureNotificationRoutes.Normalize(null), Is.EqualTo(PureNotificationRoutes.Home));
    }

    [Test]
    public void IosRefreshIdentifierMatchesPlistDeclaration()
    {
        var solutionDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        while (solutionDirectory is not null && !File.Exists(Path.Combine(solutionDirectory.FullName, "Ccw.Boxing.BoxingTrainer.sln")))
            solutionDirectory = solutionDirectory.Parent;
        Assert.That(solutionDirectory, Is.Not.Null, "Could not locate the StarterKit solution root.");
        var plist = Path.Combine(solutionDirectory!.FullName, "src/Ccw.Boxing.BoxingTrainer.Maui/Platforms/iOS/Info.plist");
        var contents = File.ReadAllText(plist);
        Assert.That(contents, Does.Contain(NotificationPlatformIds.IosRefreshTaskIdentifier));
    }
}
