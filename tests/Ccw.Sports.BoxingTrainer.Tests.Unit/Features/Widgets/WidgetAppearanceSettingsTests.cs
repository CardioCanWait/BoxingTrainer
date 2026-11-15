using System.Text;
using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Verifies that host preferences produce the bounded settings contract that the Android widget and the Swift extension both read.</summary>
[TestFixture]
public sealed class WidgetAppearanceSettingsTests
{
    [Test]
    public void DefaultAppearancePublishesExplicitCustomStyleAndKeepsTheOpacity()
    {
        var settings = PureWidgetAppearanceSettings.Create("#abcdef", .2, 60);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(settings));

        Assert.That(json.RootElement.TryGetProperty("appleAppearance", out var style), Is.True);
        Assert.That(style.GetString(), Is.EqualTo("custom"));
        Assert.That(settings.BackgroundOpacity, Is.EqualTo(.2));
    }

    [Test]
    public void ForegroundKeepsReadableColoursAndAdjustsLightBackgrounds()
    {
        Assert.That(PureWidgetAppearanceSettings.LegibleForeground("#1E1E1E", "#FF9800"), Is.EqualTo("#FF9800"));
        Assert.That(PureWidgetAppearanceSettings.LegibleForeground("#FFFFFF", "#FFFFFF"), Is.EqualTo("#666666"));
        Assert.That(PureWidgetAppearanceSettings.LegibleForeground("bad", "bad"), Is.EqualTo("#FFFFFF"));
        foreach (var background in new[] { "#FFFFFF", "#000000", "#808080", "#1E1E1E", "#FF9800", "#FF5252" })
        foreach (var preferred in new[] { "#FFFFFF", "#BBBBBB", "#FF5252", "#FF9800", "#FFC107", "#8BC34A", "#4CAF50" })
        {
            var foreground = PureWidgetAppearanceSettings.LegibleForeground(background, preferred);
            var first = Luminance(background);
            var second = Luminance(foreground);
            Assert.That((Math.Max(first, second) + .05) / (Math.Min(first, second) + .05), Is.GreaterThanOrEqualTo(4.5), background + " / " + preferred);
        }

        static double Luminance(string hex)
        {
            static double Channel(string value, int offset)
            {
                var component = Convert.ToInt32(value.Substring(offset, 2), 16) / 255d;
                return component <= .04045 ? component / 12.92 : Math.Pow((component + .055) / 1.055, 2.4);
            }

            return Channel(hex, 1) * .2126 + Channel(hex, 3) * .7152 + Channel(hex, 5) * .0722;
        }
    }

    [TestCase(null, "custom")]
    [TestCase("unknown", "custom")]
    [TestCase("SYSTEM", "custom")]
    [TestCase("custom", "custom")]
    [TestCase("system", "system")]
    public void AppleAppearanceNormalizesAndRoundTrips(string? input, string expected)
    {
        var settings = PureWidgetAppearanceSettings.Create("#ffffff", .1, 60, input);
        var decoded = JsonSerializer.Deserialize<WidgetAppearanceSettings>(JsonSerializer.Serialize(settings));

        Assert.That(decoded?.AppleAppearance, Is.EqualTo(expected));
        Assert.That(decoded?.BackgroundOpacity, Is.EqualTo(.1));
        Assert.That(decoded?.BackgroundColorHex, Is.EqualTo("#ffffff"));
    }

    [Test]
    public void DocumentWithoutAppleAppearanceDefaultsToCustom()
    {
        var settings = JsonSerializer.Deserialize<WidgetAppearanceSettings>(
            "{\"settingsVersion\":1,\"backgroundColorHex\":\"#abcdef\",\"backgroundOpacity\":0.2,\"refreshIntervalMinutes\":60}");

        Assert.That(settings?.AppleAppearance, Is.EqualTo("custom"));
    }

    [TestCase("{\"settingsVersion\":2}", true)]
    [TestCase("{\"settingsVersion\":2147483648}", true)]
    [TestCase("{\"settingsVersion\":1}", false)]
    [TestCase("{\"settingsVersion\":\"bad\"}", false)]
    [TestCase("{broken", false)]
    [TestCase("[]", false)]
    public void FutureVersionsAreProtectedBeforeDecodingKnownFields(string json, bool expected) =>
        Assert.That(PureWidgetAppearanceSettings.IsFutureVersion(Encoding.UTF8.GetBytes(json)), Is.EqualTo(expected));

    [Test]
    public void InvalidPreferencesUseSafeDefaults()
    {
        var result = PureWidgetAppearanceSettings.Create("bad", double.NaN, double.PositiveInfinity);

        Assert.That(result.BackgroundColorHex, Is.EqualTo("#1E1E1E"));
        Assert.That(result.BackgroundOpacity, Is.EqualTo(1));
        Assert.That(result.RefreshIntervalMinutes, Is.EqualTo(60));
    }

    [TestCase(0, 5)]
    [TestCase(5.9, 6)]
    [TestCase(10081, 10080)]
    public void RefreshIntervalFitsNativeIntegerBounds(double input, int expected) =>
        Assert.That(PureWidgetAppearanceSettings.Create("#123abc", .5, input).RefreshIntervalMinutes, Is.EqualTo(expected));

    [Test]
    public void AppearancePreservesValidUserChoices()
    {
        var result = PureWidgetAppearanceSettings.Create("#123abc", .25, 120);

        Assert.That(result.SettingsVersion, Is.EqualTo(1));
        Assert.That(result.BackgroundColorHex, Is.EqualTo("#123abc"));
        Assert.That(result.BackgroundOpacity, Is.EqualTo(.25));
        Assert.That(result.RefreshIntervalMinutes, Is.EqualTo(120));
    }
}
