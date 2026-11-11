namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Language;

/// <summary>
/// The device's UI culture name captured before the saved in-app language is applied. It exists because applying a
/// language overwrites the thread cultures, after which "system default" can no longer be read from
/// <c>CultureInfo.CurrentUICulture</c>. MauiProgram registers it at startup (on Android this already reflects the
/// per-app language) and <c>AppMenuViewModel</c> uses it to show the flag of the language in effect when the user
/// has not chosen one.
/// </summary>
/// <param name="Name">Culture name such as "en-US" or "zh-Hans-CN".</param>
public sealed record SystemUiCulture(string Name);
