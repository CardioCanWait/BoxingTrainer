using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Language;

/// <summary>
/// The counted words of the workout summary lines ("round" and "time") follow the plural rules of the language of the text, in every shipped language
/// and also when an unsupported device language falls back to English.
/// </summary>
[TestFixture]
public sealed class PluralSummaryTextsTests
{
    private static readonly string[] Languages =
        "en ar cs da de el es fi fil fr he hi id it ja ko ms nb nl pl pt-BR ro ru sv th tr uk vi zh-Hans zh-Hant".Split(' ');

    private readonly WorkoutTexts _texts = new();

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [TestCase("en", 1, "1 round · 15 min")]
    [TestCase("en", 2, "2 rounds · 15 min")]
    [TestCase("pl", 1, "1 runda · 15 min")]
    [TestCase("pl", 3, "3 rundy · 15 min")]
    [TestCase("pl", 5, "5 rund · 15 min")]
    [TestCase("pl", 12, "12 rund · 15 min")]
    [TestCase("pl", 21, "21 rund · 15 min")]
    [TestCase("pl", 22, "22 rundy · 15 min")]
    [TestCase("cs", 1, "1 kolo · 15 min")]
    [TestCase("cs", 3, "3 kola · 15 min")]
    [TestCase("cs", 5, "5 kol · 15 min")]
    [TestCase("ru", 21, "21 раунд · 15 мин")]
    [TestCase("ru", 3, "3 раунда · 15 мин")]
    [TestCase("ru", 5, "5 раундов · 15 мин")]
    [TestCase("uk", 21, "21 раунд · 15 хв")]
    [TestCase("uk", 3, "3 раунди · 15 хв")]
    [TestCase("uk", 5, "5 раундів · 15 хв")]
    [TestCase("ro", 1, "1 repriză · 15 min")]
    [TestCase("ro", 3, "3 reprize · 15 min")]
    [TestCase("ro", 20, "20 de reprize · 15 min")]
    [TestCase("ar", 1, "جولة واحدة · 15 دقيقة")]
    [TestCase("ar", 2, "جولتان · 15 دقيقة")]
    [TestCase("ar", 3, "3 جولات · 15 دقيقة")]
    [TestCase("ar", 11, "11 جولة · 15 دقيقة")]
    [TestCase("he", 1, "סיבוב אחד · 15 דק׳")]
    [TestCase("he", 3, "3 סיבובים · 15 דק׳")]
    [TestCase("da", 1, "1 runde · 15 min")]
    [TestCase("da", 3, "3 runder · 15 min")]
    [TestCase("de", 1, "1 Runde · 15 Min.")]
    [TestCase("de", 3, "3 Runden · 15 Min.")]
    [TestCase("el", 1, "1 γύρος · 15 λεπτά")]
    [TestCase("el", 3, "3 γύροι · 15 λεπτά")]
    [TestCase("es", 1, "1 asalto · 15 min")]
    [TestCase("es", 3, "3 asaltos · 15 min")]
    [TestCase("fi", 1, "1 erä · 15 min")]
    [TestCase("fi", 3, "3 erää · 15 min")]
    [TestCase("fr", 1, "1 round · 15 min")]
    [TestCase("fr", 3, "3 rounds · 15 min")]
    [TestCase("it", 1, "1 ripresa · 15 min")]
    [TestCase("it", 3, "3 riprese · 15 min")]
    [TestCase("nb", 1, "1 runde · 15 min")]
    [TestCase("nb", 3, "3 runder · 15 min")]
    [TestCase("nl", 1, "1 ronde · 15 min")]
    [TestCase("nl", 3, "3 rondes · 15 min")]
    [TestCase("pt-BR", 1, "1 round · 15 min")]
    [TestCase("pt-BR", 3, "3 rounds · 15 min")]
    [TestCase("sv", 1, "1 rond · 15 min")]
    [TestCase("sv", 3, "3 ronder · 15 min")]
    public void Summary_UsesTheRoundWordThatFitsTheNumber(string language, int rounds, string expected)
    {
        AppResources.Culture = CultureInfo.GetCultureInfo(language);

        Assert.That(_texts.Summary(rounds, 15), Is.EqualTo(expected));
    }

    [TestCase("en", 1, "0:20 work, 0:10 rest, 1 time")]
    [TestCase("en", 4, "0:20 work, 0:10 rest, 4 times")]
    [TestCase("pl", 1, "0:20 pracy, 0:10 przerwy, 1 raz")]
    [TestCase("pl", 3, "0:20 pracy, 0:10 przerwy, 3 razy")]
    [TestCase("pl", 21, "0:20 pracy, 0:10 przerwy, 21 razy")]
    [TestCase("ru", 3, "0:20 работы, 0:10 отдыха, 3 раза")]
    [TestCase("ru", 5, "0:20 работы, 0:10 отдыха, 5 раз")]
    [TestCase("uk", 1, "0:20 роботи, 0:10 відпочинку, 1 раз")]
    [TestCase("uk", 3, "0:20 роботи, 0:10 відпочинку, 3 рази")]
    [TestCase("uk", 5, "0:20 роботи, 0:10 відпочинку, 5 разів")]
    [TestCase("ro", 1, "0:20 efort, 0:10 pauză, o dată")]
    [TestCase("ro", 3, "0:20 efort, 0:10 pauză, de 3 ori")]
    [TestCase("ro", 20, "0:20 efort, 0:10 pauză, de 20 de ori")]
    [TestCase("ar", 1, "0:20 عمل، 0:10 راحة، مرة واحدة")]
    [TestCase("ar", 2, "0:20 عمل، 0:10 راحة، مرتان")]
    [TestCase("ar", 3, "0:20 عمل، 0:10 راحة، 3 مرات")]
    [TestCase("he", 1, "0:20 עבודה, 0:10 מנוחה, פעם אחת")]
    [TestCase("he", 3, "0:20 עבודה, 0:10 מנוחה, 3 פעמים")]
    [TestCase("da", 1, "0:20 arbejde, 0:10 pause, 1 gang")]
    [TestCase("el", 1, "0:20 δουλειά, 0:10 ξεκούραση, 1 φορά")]
    [TestCase("es", 1, "0:20 de trabajo, 0:10 de descanso, 1 vez")]
    [TestCase("fi", 1, "0:20 työtä, 0:10 lepoa, 1 kerta")]
    [TestCase("it", 1, "0:20 di lavoro, 0:10 di riposo, 1 volta")]
    [TestCase("nb", 1, "0:20 arbeid, 0:10 pause, 1 gang")]
    [TestCase("pt-BR", 1, "0:20 de trabalho, 0:10 de descanso, 1 vez")]
    [TestCase("sv", 1, "0:20 arbete, 0:10 vila, 1 gång")]
    public void Intervals_UseTheTimesWordThatFitsTheNumber(string language, int repetitions, string expected)
    {
        AppResources.Culture = CultureInfo.GetCultureInfo(language);

        Assert.That(Intervals(repetitions), Is.EqualTo(expected));
    }

    /// <summary>The resource limits count the whole template with all its plural forms, so the length a user sees is checked here.</summary>
    [TestCaseSource(nameof(Languages))]
    public void EveryLanguage_RendersEveryNumberAsAShortLine(string language)
    {
        AppResources.Culture = CultureInfo.GetCultureInfo(language);

        for (var count = 1; count <= 40; count++)
        {
            var summary = _texts.Summary(count, 99);
            var intervals = Intervals(count);

            Assert.That(summary, Does.Not.Contain("{").And.Not.Contain("|").And.Contain("99"), $"{language} {count}");
            Assert.That(summary, Has.Length.LessThanOrEqualTo(32), $"{language} {count}");
            Assert.That(intervals, Does.Not.Contain("{").And.Not.Contain("|").And.Contain("0:20").And.Contain("0:10"), $"{language} {count}");
            Assert.That(intervals, Has.Length.LessThanOrEqualTo(48), $"{language} {count}");
        }
    }

    /// <summary>Slovenian has more plural forms than the English text it is shown, so the rule has to follow the text, not the device.</summary>
    [TestCase(1, "1 round · 15 min", "0:20 work, 0:10 rest, 1 time")]
    [TestCase(3, "3 rounds · 15 min", "0:20 work, 0:10 rest, 3 times")]
    [TestCase(5, "5 rounds · 15 min", "0:20 work, 0:10 rest, 5 times")]
    public void AnUnsupportedDeviceLanguage_UsesTheEnglishRuleWithTheEnglishText(int count, string summary, string intervals)
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("sl");

        Assert.That(_texts.Summary(count, 15), Is.EqualTo(summary));
        Assert.That(Intervals(count), Is.EqualTo(intervals));
    }

    private string Intervals(int repetitions)
    {
        var schedule = new IntervalSchedule(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(10), repetitions);
        var round = new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromSeconds(1800), [Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20)], 7, TimeSpan.Zero, schedule);
        return new WorkoutSummaryTexts(_texts).Create(PureWorkoutOutline.Create(Workout([round]))).Blocks.Single().Intervals!;
    }
}
