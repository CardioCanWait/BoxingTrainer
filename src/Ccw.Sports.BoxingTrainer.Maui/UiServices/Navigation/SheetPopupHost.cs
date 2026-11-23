using CommunityToolkit.Maui.Views;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

/// <summary>
/// Keeps the screen that opened a bottom-sheet popup visible behind it. CommunityToolkit shows a popup inside its own host page, and the app-wide page style paints the screen texture on every page, which would hide
/// the screen below; the sheet clears the texture on its host page once it is on screen, so only the dimmed screen underneath shows around the sheet.
/// </summary>
internal static class SheetPopupHost
{
    /// <summary>Lets the screen behind <paramref name="popup"/> show through the popup's host page, dimmed by the overlay colour.</summary>
    public static void ShowScreenBehind(Popup popup)
    {
        ArgumentNullException.ThrowIfNull(popup);
        popup.Loaded += (_, _) =>
        {
            if (HostPageOf(popup) is { } page)
            {
                page.BackgroundImageSource = null;
            }
        };
    }

    private static Page? HostPageOf(Element element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is Page page)
            {
                return page;
            }
        }

        return null;
    }
}
