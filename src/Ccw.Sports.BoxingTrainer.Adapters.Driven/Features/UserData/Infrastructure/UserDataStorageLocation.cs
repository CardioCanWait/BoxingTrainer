using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// The on-device folder that holds the user-data documents (preferences, history, favourites). It lives in the app's private data area, so it is
/// removed with the app and never leaves the device. Tests pass a temporary folder; the app uses <see cref="ForAppData"/>.
/// </summary>
/// <param name="Directory">Absolute path of the folder; created on first write.</param>
public sealed record UserDataStorageLocation(string Directory)
{
    /// <summary>Name of the sub-folder created inside the app data directory.</summary>
    public const string FolderName = "user-data";

    /// <summary>The location inside the platform's private app data directory. Only callable at runtime on a device head.</summary>
    public static UserDataStorageLocation ForAppData() =>
        new(Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, FolderName));

    /// <summary>Returns the full path of the document file called <paramref name="fileName"/> in this location.</summary>
    /// <exception cref="UserDataStoreException">The location is not an absolute path.</exception>
    internal string PathOf(string fileName)
    {
        if (string.IsNullOrWhiteSpace(Directory) || !Path.IsPathRooted(Directory))
        {
            throw new UserDataStoreException(UserDataStoreError.Unavailable, "The user-data storage location must be an absolute path.");
        }

        return Path.Combine(Directory, fileName);
    }
}
