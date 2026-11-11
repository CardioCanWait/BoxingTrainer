using Ccw.Foundation.Ads;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Logging.Abstractions;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Monetization;

/// <summary>
/// MAUI implementation of Foundation's <see cref="IAdLoadingIndicator"/>: while an ad that was
/// not preloaded is fetched on demand (for example when the user unlocks a feature from a cold
/// start) it shows a full-screen modal with a spinner and a light-hearted message, so the wait
/// does not look like a hang. The ad provider adapters trigger it through
/// <c>AdReadinessWaiter</c>; the modal is removed again when the returned handle is disposed.
/// </summary>
public sealed class AdLoadingIndicator : IAdLoadingIndicator
{
    private readonly IAppLogger _logger;

    public AdLoadingIndicator(IAppLogger logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public IDisposable Show() => new Handle(_logger);

    /// <summary>
    /// Pushes the modal on creation and pops it on disposal. Push and pop are both queued on the
    /// main thread and the pop awaits the push, so a wait that ends almost immediately can never
    /// pop before the modal is on screen.
    /// </summary>
    private sealed class Handle : IDisposable
    {
        private readonly IAppLogger _logger;
        private readonly Task _pushed;
        private Page? _page;
        private int _disposed;

        public Handle(IAppLogger logger)
        {
            _logger = logger;
            _pushed = MainThread.InvokeOnMainThreadAsync(PushAsync);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
                return;

            _ = MainThread.InvokeOnMainThreadAsync(PopAsync);
        }

        private async Task PushAsync()
        {
            try
            {
                var navigation = Shell.Current?.Navigation
                    ?? Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
                if (navigation is null)
                    return;

                _page = BuildPage();
                await navigation.PushModalAsync(_page, animated: false);
            }
            catch (Exception ex)
            {
                _page = null;
                _logger.Error(LogCategories.Ads, "Ad loading screen could not be shown", ex);
            }
        }

        private async Task PopAsync()
        {
            await _pushed;

            var page = _page;
            if (page is null)
                return;

            try
            {
                await page.Navigation.PopModalAsync(animated: false);
            }
            catch (Exception ex)
            {
                _logger.Error(LogCategories.Ads, "Ad loading screen could not be closed", ex);
            }
        }

        private static ContentPage BuildPage() =>
            new()
            {
                BackgroundColor = Color.FromArgb("#101014"),
                Content = new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    Spacing = 20,
                    Padding = new Thickness(32),
                    Children =
                    {
                        new ActivityIndicator { IsRunning = true, Color = Colors.White },
                        new Label
                        {
                            Text = AppResources.AdLoadingMessage,
                            TextColor = Colors.White,
                            FontSize = 16,
                            HorizontalTextAlignment = TextAlignment.Center
                        }
                    }
                }
            };
    }
}
