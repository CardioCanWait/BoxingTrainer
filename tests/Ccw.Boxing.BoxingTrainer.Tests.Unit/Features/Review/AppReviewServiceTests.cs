using System.Globalization;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review;
using Ccw.Foundation.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Review;

[TestFixture]
public sealed class AppReviewServiceTests
{
    private ISettings _settings = null!;
    private IClock _clock = null!;
    private AppReviewRecordingService _recording = null!;
    private AppReviewEligibilityService _eligibility = null!;

    private readonly Dictionary<string, string> _strings = new();
    private readonly Dictionary<string, int> _ints = new();

    private DateTimeOffset _now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [SetUp]
    public void SetUp()
    {
        _strings.Clear();
        _ints.Clear();

        _settings = Substitute.For<ISettings>();
        _clock = Substitute.For<IClock>();
        _clock.UtcNow.Returns(_ => _now);

        _settings.GetString(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => _strings.GetValueOrDefault(call.ArgAt<string>(0), call.ArgAt<string>(1)));
        _settings.When(s => s.SetString(Arg.Any<string>(), Arg.Any<string>()))
            .Do(call => _strings[call.ArgAt<string>(0)] = call.ArgAt<string>(1));

        _settings.GetInt(Arg.Any<string>(), Arg.Any<int>())
            .Returns(call => _ints.GetValueOrDefault(call.ArgAt<string>(0), call.ArgAt<int>(1)));
        _settings.When(s => s.SetInt(Arg.Any<string>(), Arg.Any<int>()))
            .Do(call => _ints[call.ArgAt<string>(0)] = call.ArgAt<int>(1));

        _recording = new AppReviewRecordingService(_settings, _clock);
        _eligibility = new AppReviewEligibilityService(_settings, _clock);
    }

    // ── RecordOpen ────────────────────────────────────────────────────────────

    [Test]
    public void RecordOpen_FirstOpen_SetsOpenCountToOne()
    {
        _recording.Handle(new RecordOpenCommand());

        Assert.That(_ints[AppReviewKeys.OpenCountKey], Is.EqualTo(1));
    }

    [Test]
    public void RecordOpen_FirstOpen_SetsFirstOpenUtc()
    {
        _recording.Handle(new RecordOpenCommand());

        Assert.That(_strings[AppReviewKeys.FirstOpenUtcKey],
            Is.EqualTo(_now.ToString("O", CultureInfo.InvariantCulture)));
    }

    [Test]
    public void RecordOpen_SubsequentOpens_AccumulatesCount()
    {
        _recording.Handle(new RecordOpenCommand());
        _recording.Handle(new RecordOpenCommand());
        _recording.Handle(new RecordOpenCommand());

        Assert.That(_ints[AppReviewKeys.OpenCountKey], Is.EqualTo(3));
    }

    [Test]
    public void RecordOpen_SubsequentOpens_DoesNotOverwriteFirstOpenUtc()
    {
        var firstOpenTime = _now;
        _recording.Handle(new RecordOpenCommand());

        _now = _now.AddDays(1);
        _recording.Handle(new RecordOpenCommand());

        Assert.That(_strings[AppReviewKeys.FirstOpenUtcKey],
            Is.EqualTo(firstOpenTime.ToString("O", CultureInfo.InvariantCulture)));
    }

    // ── ShouldPrompt — open count gate ───────────────────────────────────────

    [Test]
    public void ShouldPrompt_OpenCountBelowMin_ReturnsFalse()
    {
        SimulateOpens(AppReviewKeys.MinOpenCount - 1);
        SetFirstOpenDaysAgo(10);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    [Test]
    public void ShouldPrompt_OpenCountAtMin_ReturnsTrue()
    {
        SimulateOpens(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    // ── ShouldPrompt — first open age gate ───────────────────────────────────

    [Test]
    public void ShouldPrompt_FirstOpenTooRecent_ReturnsFalse()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(AppReviewKeys.MinDaysSinceFirstOpen - 1);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    [Test]
    public void ShouldPrompt_FirstOpenExactlyMinAge_ReturnsTrue()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(AppReviewKeys.MinDaysSinceFirstOpen);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    // ── ShouldPrompt — cooldown gate ─────────────────────────────────────────

    [Test]
    public void ShouldPrompt_WithinCooldown_ReturnsFalse()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);
        SetCooldownDaysFromNow(1);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    [Test]
    public void ShouldPrompt_CooldownExpired_ReturnsTrue()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);
        SetCooldownDaysFromNow(-1);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    [Test]
    public void ShouldPrompt_NoCooldownSet_ReturnsTrue()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    // ── RecordRated ───────────────────────────────────────────────────────────

    [Test]
    public void RecordRated_SetsCooldown_180DaysFromNow()
    {
        _recording.Handle(new RecordRatedCommand());

        var expected = _now.AddDays(AppReviewKeys.RatedCooldownDays).ToString("O", CultureInfo.InvariantCulture);
        Assert.That(_strings[AppReviewKeys.CooldownUntilUtcKey], Is.EqualTo(expected));
    }

    [Test]
    public void RecordRated_ThenShouldPrompt_ReturnsFalse()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);

        _recording.Handle(new RecordRatedCommand());

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    // ── RecordLater ───────────────────────────────────────────────────────────

    [Test]
    public void RecordLater_SetsCooldown_14DaysFromNow()
    {
        _recording.Handle(new RecordLaterCommand());

        var expected = _now.AddDays(AppReviewKeys.LaterCooldownDays).ToString("O", CultureInfo.InvariantCulture);
        Assert.That(_strings[AppReviewKeys.CooldownUntilUtcKey], Is.EqualTo(expected));
    }

    [Test]
    public void RecordLater_ThenShouldPrompt_ReturnsFalse()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);

        _recording.Handle(new RecordLaterCommand());

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    // ── Edge cases ────────────────────────────────────────────────────────────

    [Test]
    public void ShouldPrompt_CorruptedFirstOpenDate_ReturnsFalse()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        _strings[AppReviewKeys.FirstOpenUtcKey] = "not-a-date";

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.False);
    }

    [Test]
    public void ShouldPrompt_CorruptedCooldownDate_ReturnsTrue()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(10);
        _strings[AppReviewKeys.CooldownUntilUtcKey] = "not-a-date";

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    [Test]
    public void ShouldPrompt_ExactBoundaryConditions_ReturnsTrue()
    {
        SetOpenCount(AppReviewKeys.MinOpenCount);
        SetFirstOpenDaysAgo(AppReviewKeys.MinDaysSinceFirstOpen);

        Assert.That(_eligibility.Handle(new ShouldPromptReviewQuery()), Is.True);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SimulateOpens(int n)
    {
        for (var i = 0; i < n; i++)
            _recording.Handle(new RecordOpenCommand());
    }

    private void SetOpenCount(int count) =>
        _ints[AppReviewKeys.OpenCountKey] = count;

    private void SetFirstOpenDaysAgo(int daysAgo) =>
        _strings[AppReviewKeys.FirstOpenUtcKey] =
            _now.AddDays(-daysAgo).ToString("O", CultureInfo.InvariantCulture);

    private void SetCooldownDaysFromNow(int days) =>
        _strings[AppReviewKeys.CooldownUntilUtcKey] =
            _now.AddDays(days).ToString("O", CultureInfo.InvariantCulture);
}
