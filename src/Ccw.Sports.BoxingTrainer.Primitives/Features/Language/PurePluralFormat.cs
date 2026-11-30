using System.Globalization;
using SmartFormat;
using SmartFormat.Extensions;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Language;

/// <summary>
/// Fills a localized text whose wording depends on a number, such as "{0:plural(pl):{} runda|{} rundy|{} rund}". The text names the plural rule of its own
/// language, so a text shown as a fallback keeps its own rule whatever language the device uses. Plain "{0}" placeholders work as with <c>string.Format</c>.
/// Built on SmartFormat with only positional arguments, plurals and default formatting enabled, so no argument is ever read through reflection.
/// </summary>
public static class PurePluralFormat
{
    private static readonly SmartFormatter Formatter = new SmartFormatter()
        .AddExtensions(new DefaultSource())
        .AddExtensions(new PluralLocalizationFormatter(), new DefaultFormatter());

    /// <summary>Returns <paramref name="template"/> with its placeholders filled from <paramref name="arguments"/>, formatted for <paramref name="culture"/>.</summary>
    public static string Format(CultureInfo culture, string template, params object[] arguments) => Formatter.Format(culture, template, arguments);
}
