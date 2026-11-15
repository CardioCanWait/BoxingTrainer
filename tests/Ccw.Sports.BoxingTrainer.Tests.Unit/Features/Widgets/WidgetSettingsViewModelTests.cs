using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Widgets;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins what the widgets page lets the user do: the saved style loads, palette taps and sliders change a live preview, Android and Apple differ where the platforms do, and saving stores bounded values and refreshes the widgets.</summary>
[TestFixture]
public sealed class WidgetSettingsViewModelTests
{
    private InMemorySettings _settings = null!;
    private IWidgetUpdaterPort _updater = null!;
    private IWidgetPinPort _pin = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = new InMemorySettings();
        _updater = Substitute.For<IWidgetUpdaterPort>();
        _pin = Substitute.For<IWidgetPinPort>();
    }

    private WidgetSettingsViewModel Create(bool apple = false) =>
        new(new WidgetAppearanceService(_settings, _updater), new WidgetPinService(_pin), new WidgetPlatformInfo(IsApple: apple, IsAndroid: !apple), new AppNavigationService());

    [Test]
    public void LoadsTheSavedStyle()
    {
        _settings.SetString(WidgetSettingsKeys.BackgroundColor, "#336699");
        _settings.SetDouble(WidgetSettingsKeys.BackgroundOpacity, 0.4);
        _settings.SetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 30);

        var sut = Create();

        Assert.That(sut.BackgroundColorHex, Is.EqualTo("#336699"));
        Assert.That(sut.Opacity, Is.EqualTo(0.4));
        Assert.That(sut.RefreshIntervalMinutes, Is.EqualTo(30));
    }

    [Test]
    public void APaletteTapChangesTheColourAndTheLivePreview()
    {
        var sut = Create();

        sut.SelectPalettePositionCommand.Execute(new Point(0.0, 0.0));

        Assert.That(sut.BackgroundColorHex, Is.EqualTo("#FF0000"));
        Assert.That(sut.PreviewColor.ToArgbHex(), Does.EndWith("FF0000"));
    }

    [Test]
    public void OnAndroidTheOpacityShapesThePreviewAndIsClampedToTheSliderRange()
    {
        var sut = Create();

        sut.Opacity = 0.5;
        Assert.That(sut.PreviewColor.Alpha, Is.EqualTo(0.5f).Within(0.01f));

        sut.Opacity = 7;
        Assert.That(sut.Opacity, Is.EqualTo(1));
        sut.Opacity = -2;
        Assert.That(sut.Opacity, Is.EqualTo(0));
    }

    [Test]
    public void OnAppleTheCustomColourIsDrawnOpaqueWhateverTheOpacity()
    {
        _settings.SetDouble(WidgetSettingsKeys.BackgroundOpacity, 0.2);

        var sut = Create(apple: true);

        Assert.That(sut.PreviewColor.Alpha, Is.EqualTo(1f));
        Assert.That(sut.IsAndroidAppearance, Is.False);
        Assert.That(sut.ShowRefreshInterval, Is.False);
    }

    [Test]
    public void ApplePicksBetweenTheSystemLookAndACustomColour()
    {
        var sut = Create(apple: true);

        sut.AppleAppearanceIndex = 0;
        Assert.That(sut.ShowSystemPreview, Is.True);
        Assert.That(sut.ShowCustomControls, Is.False);

        sut.AppleAppearanceIndex = 1;
        Assert.That(sut.ShowSystemPreview, Is.False);
        Assert.That(sut.ShowCustomControls, Is.True);
    }

    [Test]
    public void AndroidAlwaysShowsTheColourControlsAndTheRefreshInterval()
    {
        var sut = Create();

        Assert.That(sut.ShowCustomControls, Is.True);
        Assert.That(sut.ShowRefreshInterval, Is.True);
        Assert.That(sut.ShowResizeHint, Is.True);
        Assert.That(sut.ShowSystemPreview, Is.False);
    }

    [Test]
    public void TheRefreshIntervalNeverDropsBelowFiveMinutes()
    {
        var sut = Create();

        sut.RefreshIntervalMinutes = 1;

        Assert.That(sut.RefreshIntervalMinutes, Is.EqualTo(5));
    }

    [Test]
    public void TheGalleryListsEveryDeclaredWidget() =>
        Assert.That(Create().WidgetPreviews.Select(card => card.WidgetKind), Is.EqualTo(WidgetKinds.All));

    [TestCase(false)]
    [TestCase(true)]
    public async Task EveryCardCanBeAddedOnADeviceThatCannotPinAndFallsBackToInstructions(bool apple)
    {
        _pin.IsSupported.Returns(false);

        Assert.DoesNotThrowAsync(() => Create(apple).AddFromGalleryCommand.ExecuteAsync(WidgetKinds.SampleWidget));
        await _pin.DidNotReceive().RequestPinAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SavingStoresTheBoundedChoicesAndRefreshesTheWidgets()
    {
        var sut = Create();
        sut.SelectPalettePositionCommand.Execute(new Point(0.5, 0.0));
        sut.Opacity = 0.75;
        sut.RefreshIntervalMinutes = 120;

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.That(_settings.GetString(WidgetSettingsKeys.BackgroundColor, string.Empty), Is.EqualTo("#00FFFF"));
        Assert.That(_settings.GetDouble(WidgetSettingsKeys.BackgroundOpacity, 0), Is.EqualTo(0.75));
        Assert.That(_settings.GetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 0), Is.EqualTo(120));
        await _updater.Received(1).RefreshWidgetsAsync();
        await _updater.Received(1).ScheduleAutoRefreshAsync();
    }

    [Test]
    public async Task SavingOnAppleStoresTheChosenAppearance()
    {
        var sut = Create(apple: true);
        sut.AppleAppearanceIndex = 0;

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.That(_settings.GetString(WidgetSettingsKeys.AppleAppearance, string.Empty), Is.EqualTo("system"));
    }

    [Test]
    public async Task AddingAWidgetAsksThePlatformToPinItsKind()
    {
        _pin.IsSupported.Returns(true);
        _pin.RequestPinAsync(WidgetKinds.SampleWidget, Arg.Any<CancellationToken>()).Returns(true);

        await Create().AddFromGalleryCommand.ExecuteAsync(WidgetKinds.SampleWidget);

        await _pin.Received(1).RequestPinAsync(WidgetKinds.SampleWidget, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AddingAWidgetTheLauncherDeclinesStillCompletesBecauseTheInstructionsOpenInstead()
    {
        _pin.IsSupported.Returns(true);
        _pin.RequestPinAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        Assert.DoesNotThrowAsync(() => Create().AddFromGalleryCommand.ExecuteAsync(WidgetKinds.SampleWidget));
        await _pin.Received(1).RequestPinAsync(WidgetKinds.SampleWidget, Arg.Any<CancellationToken>());
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("NoSuchWidget")]
    public async Task AddingAnEmptyOrUnknownKindNeverReachesThePlatform(string? kind)
    {
        _pin.IsSupported.Returns(true);

        await Create().AddFromGalleryCommand.ExecuteAsync(kind);

        await _pin.DidNotReceive().RequestPinAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void TransparencyIsTheOppositeOfOpacityAtBothEnds()
    {
        var sut = Create();

        sut.Opacity = 1;
        Assert.That(sut.Transparency, Is.EqualTo(0).Within(0.0001));
        sut.Opacity = 0;
        Assert.That(sut.Transparency, Is.EqualTo(1).Within(0.0001));

        sut.Transparency = 0.25;
        Assert.That(sut.Opacity, Is.EqualTo(0.75).Within(0.0001));
        sut.Transparency = 9;
        Assert.That(sut.Opacity, Is.EqualTo(0));
    }

    [TestCase(1.0, 0.0f)]
    [TestCase(0.0, 1.0f)]
    [TestCase(0.25, 0.75f)]
    public void ThePreviewDescriptionNamesTheTransparencyNotTheOpacity(double opacity, float expectedTransparency)
    {
        var sut = Create();

        sut.Opacity = opacity;

        Assert.That(sut.PreviewDescription, Does.EndWith(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.TransparencyFormat, expectedTransparency)));
    }
}
