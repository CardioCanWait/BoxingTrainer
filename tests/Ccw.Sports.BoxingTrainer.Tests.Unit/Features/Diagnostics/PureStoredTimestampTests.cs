using System.Globalization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Diagnostics;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Diagnostics;

/// <summary>
/// Verifies that <see cref="PureStoredTimestamp"/> formats and parses timestamps in a
/// culture-independent ISO 8601 UTC form across system and application culture switches.
/// </summary>
[TestFixture]
public sealed class PureStoredTimestampTests
{
    private CultureInfo _originalCulture = CultureInfo.CurrentCulture;

    [SetUp]
    public void SetUp() => _originalCulture = CultureInfo.CurrentCulture;

    [TearDown]
    public void TearDown() => CultureInfo.CurrentCulture = _originalCulture;

    [Test]
    public void Format_ThenTryParse_ReturnsTheSameInstant()
    {
        var source = new DateTime(2026, 10, 21, 2, 0, 0, DateTimeKind.Utc);

        var parsed = PureStoredTimestamp.TryParse(PureStoredTimestamp.Format(source), out var result);

        Assert.That(parsed, Is.True);
        Assert.That(result, Is.EqualTo(source));
        Assert.That(result.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [TestCase("pl-PL")]
    [TestCase("en-US")]
    [TestCase("de-DE")]
    [TestCase("ar-SA")]
    public void Format_AndTryParse_DoNotDependOnTheCurrentCulture(string cultureName)
    {
        var source = new DateTime(2026, 10, 5, 23, 30, 15, DateTimeKind.Utc);
        var stored = PureStoredTimestamp.Format(source);

        CultureInfo.CurrentCulture = new CultureInfo(cultureName);
        var parsed = PureStoredTimestamp.TryParse(stored, out var result);

        Assert.That(stored, Is.EqualTo("2026-10-05T23:30:15.0000000Z"));
        Assert.That(parsed, Is.True);
        Assert.That(result, Is.EqualTo(source));
    }

    [Test]
    public void Format_TreatsUnspecifiedAsUtc()
    {
        var unspecified = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified);

        Assert.That(PureStoredTimestamp.Format(unspecified), Is.EqualTo("2026-01-02T03:04:05.0000000Z"));
    }

    [Test]
    public void Format_ConvertsLocalToUtc()
    {
        var local = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Local);
        var expectedUtc = local.ToUniversalTime();

        var formatted = PureStoredTimestamp.Format(local);
        var parsed = PureStoredTimestamp.TryParse(formatted, out var result);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(result, Is.EqualTo(expectedUtc));
            Assert.That(result.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(formatted, Does.EndWith("Z"));
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("not a date")]
    [TestCase("21.10.2026 02:00:00 PM extra")]
    public void TryParse_RejectsEmptyOrUnreadableValues(string? raw)
    {
        Assert.That(PureStoredTimestamp.TryParse(raw, out _), Is.False);
    }
}
