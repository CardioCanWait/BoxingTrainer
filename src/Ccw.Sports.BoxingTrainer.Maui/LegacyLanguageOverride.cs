using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Removes the in-app language override that older builds persisted from a debug page which no longer exists.
/// The app now follows the Android system or per-app language only; a leftover value would otherwise be
/// ignored by the code but keeps cluttering the settings store, so <see cref="App"/> clears it once at startup.
/// </summary>
public static class LegacyLanguageOverride
{
    /// <summary>The settings key older builds used to store the forced language code.</summary>
    public const string Key = "debug_language_override";

    /// <summary>Deletes the legacy override from <paramref name="settings"/>, leaving every other setting untouched.</summary>
    public static void Clear(ISettings settings) => settings.Remove(Key);
}
