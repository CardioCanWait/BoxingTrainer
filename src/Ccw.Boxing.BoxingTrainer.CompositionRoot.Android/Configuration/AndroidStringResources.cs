namespace Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.Configuration;

/// <summary>
/// Reads build-time configuration that the Android head ships as string resources instead of compiled constants.
/// Exists because values that differ per <c>CcwEnvironment</c> (Dev/Prod) and store flavor, such as AdMob ids and the
/// environment name, are selected by MSBuild as resource files, so the same C# runs in every variant. Used by
/// <see cref="AdMobAdIds"/> and by the telemetry setup; it never inspects types or members, it only asks the Android
/// resource system for a named string of the running app package.
/// </summary>
internal static class AndroidStringResources
{
    /// <summary>Returns the string resource <paramref name="name"/> of the running app.</summary>
    /// <exception cref="InvalidOperationException">The resource is not part of this build variant.</exception>
    internal static string Get(string name)
    {
        var context = global::Android.App.Application.Context;
        var resources = context.Resources
            ?? throw new InvalidOperationException("Android application resources are not available yet.");

        var id = resources.GetIdentifier(name, "string", context.PackageName);
        if (id == 0)
        {
            throw new InvalidOperationException(
                $"Android string resource '{name}' is missing. It is supplied by Platforms/Android/Environments/<CcwEnvironment>/ for the selected environment and store flavor.");
        }

        return resources.GetString(id)
            ?? throw new InvalidOperationException($"Android string resource '{name}' is empty.");
    }
}
