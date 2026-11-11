namespace Ccw.Boxing.BoxingTrainer.CompositionRoot.Android.Configuration;

/// <summary>
/// Reads the Sentry DSN of the Huawei build from the <c>sentry-dsn.txt</c> Android asset. The DSN is a deployment secret
/// that never lives in source: the developer or the pipeline places <c>huawei/&lt;env&gt;/android/sentry-dsn.txt</c> (git-ignored)
/// before the build and the Android head packages it as an asset (see huawei/README.md). The Foundation Sentry provider calls
/// <see cref="Read"/> only after the user's consent allows crash reporting. A missing or empty asset yields null, which keeps
/// crash reporting idle instead of failing the app.
/// </summary>
internal static class SentryDsnAsset
{
    private const string AssetName = "sentry-dsn.txt";

    /// <summary>Returns the trimmed DSN, or null when the build carries no DSN asset or it is empty.</summary>
    internal static string? Read()
    {
        var assets = global::Android.App.Application.Context.Assets;
        if (assets is null)
            return null;

        try
        {
            using var stream = assets.Open(AssetName);
            using var reader = new StreamReader(stream);
            var dsn = reader.ReadToEnd().Trim();
            return dsn.Length == 0 ? null : dsn;
        }
        catch (Java.IO.FileNotFoundException)
        {
            return null;
        }
    }
}
