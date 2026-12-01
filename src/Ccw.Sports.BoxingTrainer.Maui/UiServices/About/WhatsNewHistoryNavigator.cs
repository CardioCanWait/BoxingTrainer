using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Foundation.WhatsNew;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.About;

/// <summary>
/// Lets Foundation's What's new popup offer "Show previous changes": it opens the About &amp; Privacy page on its About tab,
/// which lists the release notes of the released versions, through <see cref="IAppNavigationService"/> so the popup never
/// knows the app's routes. Foundation calls it after the popup has closed.
/// </summary>
public sealed class WhatsNewHistoryNavigator(IAppNavigationService navigation) : IWhatsNewHistoryNavigator
{
    /// <inheritdoc />
    public Task ShowHistoryAsync() => navigation.NavigateToReleaseHistoryAsync();
}
