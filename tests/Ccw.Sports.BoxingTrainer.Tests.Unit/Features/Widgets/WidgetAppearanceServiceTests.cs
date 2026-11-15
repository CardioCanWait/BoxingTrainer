using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins the widgets page's persistence: saved choices are bounded before they are stored, the stored values load back, and placed widgets are told to redraw only after the settings are written.</summary>
[TestFixture]
public sealed class WidgetAppearanceServiceTests
{
    private sealed class FakeUpdater(InMemorySettings settings) : IWidgetUpdaterPort
    {
        public List<string> Calls { get; } = [];
        public string? BackgroundWhenRefreshed { get; private set; }

        public Task RefreshWidgetsAsync()
        {
            Calls.Add("refresh");
            BackgroundWhenRefreshed = settings.GetString(WidgetSettingsKeys.BackgroundColor, "unset");
            return Task.CompletedTask;
        }

        public Task ScheduleAutoRefreshAsync()
        {
            Calls.Add("schedule");
            return Task.CompletedTask;
        }
    }

    private InMemorySettings _settings = null!;
    private FakeUpdater _updater = null!;
    private WidgetAppearanceService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = new InMemorySettings();
        _updater = new FakeUpdater(_settings);
        _service = new WidgetAppearanceService(_settings, _updater);
    }

    [Test]
    public void Load_ReturnsTheDefaultsBeforeAnythingWasSaved()
    {
        var loaded = _service.Handle(new GetWidgetAppearanceQuery());

        Assert.That(loaded, Is.EqualTo(PureWidgetAppearanceSettings.Create(null, 1, 60)));
        Assert.That(loaded.AppleAppearance, Is.EqualTo("custom"));
    }

    [Test]
    public async Task Save_StoresTheBoundedChoicesAndLoadReturnsThem()
    {
        await _service.Handle(new SaveWidgetAppearanceCommand("#123abc", 0.25, 120, "system"));

        var loaded = _service.Handle(new GetWidgetAppearanceQuery());

        Assert.That(loaded.BackgroundColorHex, Is.EqualTo("#123abc"));
        Assert.That(loaded.BackgroundOpacity, Is.EqualTo(0.25));
        Assert.That(loaded.RefreshIntervalMinutes, Is.EqualTo(120));
        Assert.That(loaded.AppleAppearance, Is.EqualTo("system"));
        Assert.That(_settings.GetString(WidgetSettingsKeys.AppleAppearance, string.Empty), Is.EqualTo("system"));
    }

    [Test]
    public async Task Save_NeverStoresValuesOutsideTheContract()
    {
        var saved = await _service.Handle(new SaveWidgetAppearanceCommand("not a colour", 7, 1, "weird"));

        Assert.That(saved.BackgroundColorHex, Is.EqualTo("#1E1E1E"));
        Assert.That(saved.BackgroundOpacity, Is.EqualTo(1));
        Assert.That(saved.RefreshIntervalMinutes, Is.EqualTo(5));
        Assert.That(saved.AppleAppearance, Is.EqualTo("custom"));
        Assert.That(_settings.GetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 0), Is.EqualTo(5));
    }

    [Test]
    public async Task Save_RedrawsTheWidgetsAfterTheSettingsAreWrittenAndRearmsTheSchedule()
    {
        await _service.Handle(new SaveWidgetAppearanceCommand("#abcdef", 1, 60, "custom"));

        Assert.That(_updater.Calls, Is.EqualTo(new[] { "refresh", "schedule" }));
        Assert.That(_updater.BackgroundWhenRefreshed, Is.EqualTo("#abcdef"), "the widgets must read the new colour when they redraw");
    }

    [Test]
    public void Load_BoundsValuesThatWereStoredOutOfRange()
    {
        _settings.SetString(WidgetSettingsKeys.BackgroundColor, "garbage");
        _settings.SetDouble(WidgetSettingsKeys.BackgroundOpacity, double.NaN);
        _settings.SetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 99999);

        var loaded = _service.Handle(new GetWidgetAppearanceQuery());

        Assert.That(loaded.BackgroundColorHex, Is.EqualTo("#1E1E1E"));
        Assert.That(loaded.BackgroundOpacity, Is.EqualTo(1));
        Assert.That(loaded.RefreshIntervalMinutes, Is.EqualTo(10080));
    }
}
