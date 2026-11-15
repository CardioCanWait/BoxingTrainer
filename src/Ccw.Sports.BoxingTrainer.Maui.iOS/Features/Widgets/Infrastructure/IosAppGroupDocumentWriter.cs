using System.Runtime.ExceptionServices;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using global::Foundation;

namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Widgets.Infrastructure;

/// <summary>
/// Writes one small host-owned JSON document into the shared widget App Group container (<see cref="WidgetStorage.AppGroup"/>) with file coordination and an
/// atomic replace, so the widget extension never reads a half-written file. Used by <see cref="IosWidgetSettingsWriter"/>; a document whose
/// <c>isFutureVersion</c> check says it was written by a newer app version is left untouched.
/// </summary>
internal static class IosAppGroupDocumentWriter
{
    /// <summary>Returns true when the document was replaced, false when a newer version's document was kept.</summary>
    public static bool Write(string fileName, byte[] bytes, Func<string, bool> isFutureVersion, CancellationToken cancellationToken)
    {
        using var container = NSFileManager.DefaultManager.GetContainerUrl(WidgetStorage.AppGroup)
            ?? throw new IOException("The widget App Group container is unavailable.");
        using var url = NSUrl.FromFilename(Path.Combine(container.Path!, fileName));
        using var coordinator = new NSFileCoordinator();
        ExceptionDispatchInfo? failure = null;
        var published = false;
        coordinator.CoordinateWrite(url, NSFileCoordinatorWritingOptions.ForReplacing, out var error, coordinatedUrl =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (isFutureVersion(coordinatedUrl.Path!))
                    return;
                using var data = NSData.FromArray(bytes);
                if (!data.Save(coordinatedUrl, NSDataWritingOptions.Atomic, out var writeError))
                {
                    using (writeError)
                        throw new IOException(writeError?.LocalizedDescription ?? "Widget document publication failed.");
                }

                published = true;
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        using (error)
        {
            failure?.Throw();
            if (error is not null)
                throw new IOException(error.LocalizedDescription);
        }

        return published;
    }
}
