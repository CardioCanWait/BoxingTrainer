using Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Privacy;

[TestFixture]
public class PurePrivacyPolicyUrlTests
{
    [TestCase("zh")]
    [TestCase("zh-CN")]
    [TestCase("zh-Hans")]
    [TestCase("zh-Hant-TW")]
    [TestCase("ZH-cn")]
    [TestCase(" zh_CN ")]
    public void For_ChineseCultures_ReturnsChinesePolicy(string culture) =>
        Assert.That(PurePrivacyPolicyUrl.For(culture), Is.EqualTo(PurePrivacyPolicyUrl.SimplifiedChinese));

    [TestCase("en")]
    [TestCase("pt-BR")]
    [TestCase("zhuang")]
    [TestCase("")]
    [TestCase(null)]
    public void For_OtherCultures_ReturnsEnglishPolicy(string? culture) =>
        Assert.That(PurePrivacyPolicyUrl.For(culture), Is.EqualTo(PurePrivacyPolicyUrl.English));
}
