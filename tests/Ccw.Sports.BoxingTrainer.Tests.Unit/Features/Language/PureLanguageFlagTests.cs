using Ccw.Sports.BoxingTrainer.Primitives.Features.Language;
using Ccw.Foundation.Language;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Language;

/// <summary>
/// Verifies that <see cref="PureLanguageFlag"/> resolves flags for explicit choices,
/// aliases, system language culture codes, and unknown fallbacks.
/// </summary>
[TestFixture]
public class PureLanguageFlagTests
{
    private static string Resolve(string selected, string system) =>
        PureLanguageFlag.Resolve(selected, system, LanguageFlags.For, LanguageFlags.Globe);

    [Test]
    public void ExplicitChoiceUsesPickerFlag() =>
        Assert.That(Resolve("pl", "en-US"), Is.EqualTo(LanguageFlags.For("pl")));

    [TestCase("en-US", "en")]
    [TestCase("pt-BR", "pt-BR")]
    [TestCase("de-AT", "de")]
    [TestCase("iw-IL", "he")]
    [TestCase("in-ID", "id")]
    [TestCase("no-NO", "nb")]
    [TestCase("zh-CN", "zh-Hans")]
    [TestCase("zh-Hans-CN", "zh-Hans")]
    [TestCase("zh-TW", "zh-Hant")]
    [TestCase("zh-Hant-HK", "zh-Hant")]
    [TestCase("ar_EG", "ar")]
    public void SystemDefaultUsesDeviceLanguageFlag(string system, string expectedCode) =>
        Assert.That(Resolve(string.Empty, system), Is.EqualTo(LanguageFlags.For(expectedCode)));

    [TestCase("")]
    [TestCase("xx-YY")]
    public void UnknownSystemCultureFallsBackToGlobe(string system) =>
        Assert.That(Resolve(string.Empty, system), Is.EqualTo(LanguageFlags.Globe));
}
