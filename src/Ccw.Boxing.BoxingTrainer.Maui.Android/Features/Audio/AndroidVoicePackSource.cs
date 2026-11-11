using Android.Content;
using Android.Content.Res;
using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Audio;

/// <summary>
/// Finds the recording of one fragment of a named voice pack. Downloaded packs live in the app's private files folder and shipped packs in the
/// APK assets, both using the relative layout of <see cref="PureVoicePackLayout"/>; the files folder wins so a downloaded pack can replace a bundled
/// one with the same id. Only the named pack is ever consulted, never "the active one". Bundled recordings must be stored uncompressed in the APK
/// (m4a, mp3 and ogg are by default) because MediaPlayer reads them through a file descriptor.
/// </summary>
internal static class AndroidVoicePackSource
{
    /// <summary>Opens the recording of <paramref name="key"/> in pack <paramref name="voiceId"/>.</summary>
    /// <exception cref="InvalidOperationException">The pack or fragment is not installed, or the voice id is unsafe.</exception>
    public static AssetFileDescriptor Open(Context context, string voiceId, AudioFragmentKey key)
    {
        if (!PureVoicePackLayout.IsSafeVoiceId(voiceId))
        {
            throw new InvalidOperationException($"Voice pack id '{voiceId}' is not valid.");
        }

        var candidates = PureVoicePackLayout.Candidates(voiceId, key);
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
                        AssetFileDescriptor.UnknownLength);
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

        throw new InvalidOperationException($"Voice pack '{voiceId}' has no recording for '{key}'.");
    }
}
