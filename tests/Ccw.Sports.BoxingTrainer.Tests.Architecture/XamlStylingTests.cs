using System.Xml;
using System.Xml.Linq;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Architecture;

/// <summary>
/// Keeps the styling architecture of the MAUI head intact: raw colours live only in <c>Resources/Styles/Semantic.xaml</c>, and screens never restate a colour or a numeric
/// font size, they use the shared styles and tokens. A screen that needs a new look adds a style or token under <c>Resources/Styles</c> instead of a literal, so the app
/// stays consistent and a re-theme only touches one file.
/// </summary>
[TestFixture]
public sealed class XamlStylingTests
{
    private static readonly string[] StyleFiles = ["Semantic.xaml"];

    private static readonly HashSet<string> ColorProperties = new(StringComparer.Ordinal)
    {
        "Color",
        "Stroke",
        "Background",
        "Foreground",
    };

    [Test]
    public void ScreenXaml_DoesNotRestateColoursOrFontSizes()
    {
        var offences = ScreenFiles()
            .SelectMany(file => FindOffences(file, checkFontSize: true))
            .ToArray();

        Assert.That(offences, Is.Empty, "Use a shared style or token from Resources/Styles instead of a literal:\n" + string.Join('\n', offences));
    }

    [Test]
    public void StyleXaml_KeepsRawColoursInSemanticXamlOnly()
    {
        var offences = Directory
            .GetFiles(Path.Combine(MauiRoot(), "Resources", "Styles"), "*.xaml")
            .Where(file => !StyleFiles.Contains(Path.GetFileName(file), StringComparer.Ordinal))
            .SelectMany(file => FindOffences(file, checkFontSize: false))
            .ToArray();

        Assert.That(offences, Is.Empty, "Raw colours belong in Resources/Styles/Semantic.xaml; reference a token elsewhere:\n" + string.Join('\n', offences));
    }

    [Test]
    public void FindOffences_RejectsNestedColourElementsAndColourResources()
    {
        var nested = WriteTemp("<Label xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"><Label.TextColor><Color>Red</Color></Label.TextColor></Label>");
        var resource = WriteTemp("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\"><Color x:Key=\"NewColor\">#123456</Color></ResourceDictionary>");
        var token = WriteTemp("<Label xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"><Label.TextColor><StaticResource Key=\"TextPrimary\" /></Label.TextColor></Label>");

        Assert.Multiple(() =>
        {
            Assert.That(FindOffences(nested, checkFontSize: false), Is.Not.Empty, "A nested literal colour must be reported.");
            Assert.That(FindOffences(resource, checkFontSize: false), Is.Not.Empty, "A Color resource outside Semantic.xaml must be reported.");
            Assert.That(FindOffences(token, checkFontSize: false), Is.Empty, "A token reference must be accepted.");
        });
    }

    private static string WriteTemp(string xml)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".xaml");
        File.WriteAllText(path, xml);
        return path;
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

    internal static IEnumerable<string> FindOffences(string file, bool checkFontSize)
    {
        var document = XDocument.Load(file, LoadOptions.SetLineInfo);
        var relativePath = Path.GetRelativePath(MauiRoot(), file);

        foreach (var element in document.Descendants())
        {
            var location = $"{relativePath}:{((IXmlLineInfo)element).LineNumber}";

            foreach (var offence in AttributeOffences(element, location, checkFontSize)
                         .Concat(PropertyElementOffences(element, location, checkFontSize))
                         .Concat(ColorElementOffences(element, location))
                         .Concat(SetterOffences(element, location, checkFontSize)))
            {
                yield return offence;
            }
        }
    }

    private static IEnumerable<string> AttributeOffences(XElement element, string location, bool checkFontSize)
    {
        foreach (var attribute in element.Attributes())
        {
            var name = attribute.Name.LocalName;
            var value = attribute.Value.Trim();

            if (IsColorProperty(name) && IsLiteralValue(value))
            {
                yield return $"{location}: {name}=\"{value}\"";
            }

            if (checkFontSize && name == "FontSize" && IsNumericLiteral(value))
            {
                yield return $"{location}: FontSize=\"{value}\"";
            }
        }
    }

    private static IEnumerable<string> PropertyElementOffences(XElement element, string location, bool checkFontSize)
    {
        var dotIndex = element.Name.LocalName.IndexOf('.');
        if (dotIndex <= 0 || element.HasElements)
        {
            yield break;
        }

        var propertyName = element.Name.LocalName[(dotIndex + 1)..];
        var elementValue = element.Value.Trim();
        var isOffence = (IsColorProperty(propertyName) && IsLiteralValue(elementValue))
                        || (checkFontSize && propertyName == "FontSize" && IsNumericLiteral(elementValue));
        if (isOffence)
        {
            yield return $"{location}: <{element.Name.LocalName}>{elementValue}</{element.Name.LocalName}>";
        }
    }

    private static IEnumerable<string> ColorElementOffences(XElement element, string location)
    {
        if (element.Name.LocalName == "Color" && !element.HasElements && IsLiteralValue(element.Value.Trim()))
        {
            yield return $"{location}: <Color>{element.Value.Trim()}</Color>";
        }
    }

    private static IEnumerable<string> SetterOffences(XElement element, string location, bool checkFontSize)
    {
        if (element.Name.LocalName != "Setter")
        {
            yield break;
        }

        var property = element.Attribute("Property")?.Value.Trim();
        var setterValue = element.Attribute("Value")?.Value.Trim();
        if (property is null || setterValue is null)
        {
            yield break;
        }

        if (IsColorProperty(property) && IsLiteralValue(setterValue))
        {
            yield return $"{location}: Setter {property}=\"{setterValue}\"";
        }

        if (checkFontSize && property == "FontSize" && IsNumericLiteral(setterValue))
        {
            yield return $"{location}: Setter FontSize=\"{setterValue}\"";
        }
    }

    private static bool IsColorProperty(string propertyName) =>
        propertyName.EndsWith("Color", StringComparison.Ordinal) || ColorProperties.Contains(propertyName);

    private static bool IsLiteralValue(string value) =>
        value.Length > 0 && !value.StartsWith('{');

    private static bool IsNumericLiteral(string value) =>
        value.Length > 0 && char.IsDigit(value[0]);

    private static string MauiRoot() =>
        Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "src", "Ccw.Sports.BoxingTrainer.Maui"));
}
