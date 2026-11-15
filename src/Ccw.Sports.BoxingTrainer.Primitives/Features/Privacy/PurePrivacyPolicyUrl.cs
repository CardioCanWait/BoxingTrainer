namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Privacy;

/// <summary>
/// Chooses the address of the privacy policy page for the language in effect. The policy is published in English and in
/// Simplified Chinese (required for users in mainland China); every Chinese culture gets the Chinese page because it is
/// the closest published language, and every other culture gets the English page. Used by the privacy policy prompt and
/// the drawer link in the MAUI head, which only open the returned address.
/// </summary>
public static class PurePrivacyPolicyUrl
{
    /// <summary>Address of the English privacy policy, also the fallback for languages without their own page.</summary>
    public const string English = "https://cardiocanwait.com/boxingtrainer/privacy.html";

    /// <summary>Address of the Simplified Chinese privacy policy.</summary>
    public const string SimplifiedChinese = "https://cardiocanwait.com/boxingtrainer/zh-hans/privacy.html";

    /// <summary>
    /// Returns the policy address for <paramref name="cultureName"/> (for example "zh-CN", "zh-Hant-TW", "pt-BR");
    /// an empty or unknown name gives the English page.
    /// </summary>
    public static string For(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return English;
        }

        var name = cultureName.Trim();
        var isChinese = name.Equals("zh", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("zh-", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("zh_", StringComparison.OrdinalIgnoreCase);
        return isChinese ? SimplifiedChinese : English;
    }
}
