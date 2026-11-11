using Foundation;

namespace Ccw.Boxing.BoxingTrainer.CompositionRoot.iOS.Configuration;

/// <summary>
/// Reads the environment and ad identifiers selected by MSBuild from the signed
/// app manifest so native composition cannot silently fall back to production.
/// </summary>
internal static class IosBuildConfiguration
{
    /// <summary>Gets an explicitly configured manifest value, failing if packaging omitted it.</summary>
    internal static string GetRequiredString(string key)
    {
        var value = NSBundle.MainBundle.ObjectForInfoDictionary(key)?.ToString();
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Missing iOS manifest configuration '{key}'. Build with CcwEnvironment=Dev|Prod.");
    }
}
