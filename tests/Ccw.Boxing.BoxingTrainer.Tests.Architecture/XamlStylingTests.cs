using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Keeps the styling architecture of the MAUI head intact: raw colours live only in <c>Resources/Styles/Semantic.xaml</c>, and screens never restate a colour or a numeric
/// font size, they use the shared styles and tokens. A screen that needs a new look adds a style or token under <c>Resources/Styles</c> instead of a literal, so the app
/// stays consistent and a re-theme only touches one file.
/// </summary>
[TestFixture]
public sealed class XamlStylingTests
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    private static readonly Regex HexColorLiteral = new("=\"#[0-9A-Fa-f]{3,8}\"", RegexOptions.Compiled, MatchTimeout);

    private static readonly Regex NamedColorLiteral = new(
        "(?:Color|Stroke|Background|Foreground)=\"(?:Black|White|Red|Green|Blue|Gray|Grey|Yellow|Orange|Transparent|Silver)\"",
        RegexOptions.Compiled,
        MatchTimeout);

    private static readonly Regex SetterColorLiteral = new(
        "Value=\"(?:#[0-9A-Fa-f]{3,8}|Black|White|Red|Green|Blue|Gray|Grey|Yellow|Orange|Transparent|Silver)\"",
        RegexOptions.Compiled,
        MatchTimeout);

    private static readonly Regex NumericFontSize = new("FontSize=\"[0-9]", RegexOptions.Compiled, MatchTimeout);

    private static readonly string[] StyleFiles = ["Semantic.xaml"];

    [Test]
    public void ScreenXaml_DoesNotRestateColoursOrFontSizes()
    {
        var offences = ScreenFiles()
            .SelectMany(file => FindOffences(file, [HexColorLiteral, NamedColorLiteral, SetterColorLiteral, NumericFontSize]))
            .ToArray();

        Assert.That(offences, Is.Empty, "Use a shared style or token from Resources/Styles instead of a literal:\n" + string.Join('\n', offences));
    }

    [Test]
    public void StyleXaml_KeepsRawColoursInSemanticXamlOnly()
    {
        var offences = Directory
            .GetFiles(Path.Combine(MauiRoot(), "Resources", "Styles"), "*.xaml")
            .Where(file => !StyleFiles.Contains(Path.GetFileName(file), StringComparer.Ordinal))
            .SelectMany(file => FindOffences(file, [HexColorLiteral, NamedColorLiteral, SetterColorLiteral]))
            .ToArray();

        Assert.That(offences, Is.Empty, "Raw colours belong in Resources/Styles/Semantic.xaml; reference a token elsewhere:\n" + string.Join('\n', offences));
    }

    private static IEnumerable<string> ScreenFiles()
    {
        var root = MauiRoot();
        var stylesDirectory = Path.Combine(root, "Resources", "Styles") + Path.DirectorySeparatorChar;
        return Directory
            .EnumerateFiles(root, "*.xaml", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(stylesDirectory, StringComparison.Ordinal))
            .Where(file => !IsBuildOutput(root, file));
    }

    private static bool IsBuildOutput(string root, string file)
    {
        var relative = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar);
        return relative.Contains("bin", StringComparer.Ordinal) || relative.Contains("obj", StringComparer.Ordinal);
    }

    private static IEnumerable<string> FindOffences(string file, Regex[] patterns)
    {
        var lines = File.ReadAllLines(file);
        for (var index = 0; index < lines.Length; index++)
        {
            if (patterns.Any(pattern => pattern.IsMatch(lines[index])))
            {
                yield return $"{Path.GetRelativePath(MauiRoot(), file)}:{index + 1}: {lines[index].Trim()}";
            }
        }
    }

    private static string MauiRoot() =>
        Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "src", "Ccw.Boxing.BoxingTrainer.Maui"));
}
