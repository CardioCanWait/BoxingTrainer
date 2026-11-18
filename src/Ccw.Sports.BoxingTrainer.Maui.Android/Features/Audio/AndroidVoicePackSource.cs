using Android.Content;
using Android.Content.Res;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Finds the recording of one fragment of a named voice pack. Downloaded packs live in the app's private files folder and shipped packs in the
/// APK assets, both using the relative layout of <see cref="PureVoicePackLayout"/>; the files folder wins so a downloaded pack can replace a bundled
/// one with the same id. Only the named pack is ever consulted, never "the active one". Bundled recordings must be stored uncompressed in the APK
/// (m4a, mp3 and ogg are by default) because MediaPlayer reads them through a file descriptor.
/// </summary>
internal static class AndroidVoicePackSource
{
    /// <summary>Opens the recording of <paramref name="key"/> in asset folder <paramref name="assetFolder"/>.</summary>
    /// <exception cref="InvalidOperationException">The asset folder or fragment is not installed, or the folder is unsafe.</exception>
    public static AssetFileDescriptor Open(Context context, string assetFolder, AudioFragmentKey key)
    {
        if (!PureVoicePackLayout.IsSafeAssetFolder(assetFolder))
        {
            throw new InvalidOperationException($"Voice asset folder '{assetFolder}' is not valid.");
        }

        var candidates = PureVoicePackLayout.Candidates(assetFolder, key);
        var filesDirectory = context.FilesDir?.AbsolutePath;
        if (filesDirectory is not null)
        {
            foreach (var relative in candidates)
            {
                var path = Path.Combine(filesDirectory, relative);
                if (File.Exists(path))
                {
                    using var file = new Java.IO.File(path);
                    return new AssetFileDescriptor(
                        global::Android.OS.ParcelFileDescriptor.Open(file, global::Android.OS.ParcelFileMode.ReadOnly)!,
                        0,
                        file.Length());
                }
            }
        }

        var assets = context.Assets;
        if (assets is not null)
        {
            foreach (var relative in candidates)
            {
                try
                {
                    return assets.OpenFd(relative);
                }
                catch (Java.IO.FileNotFoundException)
                {
                    // Not bundled under this extension; try the next one.
                }
            }
        }

        throw new InvalidOperationException($"Voice asset folder '{assetFolder}' has no recording for '{key}'.");
    }
}
