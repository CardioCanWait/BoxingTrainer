using Ccw.Boxing.BoxingTrainer.Maui.Features.Privacy.Views;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Privacy;

/// <summary>
/// Shows <see cref="PrivacyChoicesPage"/> modally so Privacy settings on the Huawei build asks both privacy questions on one
/// screen. The Huawei consent provider (wired in the Android composition root through the
/// <c>HuaweiPrivacyChoicesPrompt</c> key) calls <see cref="ShowAsync"/> with the stored answers and stores what it returns; null
/// means the user cancelled. The page is pushed and popped on the UI thread and the page is closed again whatever the answer.
/// </summary>
public sealed class PrivacyChoicesPromptService(PrivacyPolicyService policy)
{
    /// <summary>Asks for both answers starting from <paramref name="current"/>; null when the user cancelled or no window is available.</summary>
    public async Task<(bool AdsPersonalized, bool CrashReports)?> ShowAsync((bool AdsPersonalized, bool CrashReports) current)
    {
        var page = await MainThread.InvokeOnMainThreadAsync(() => new PrivacyChoicesPage(current.AdsPersonalized, current.CrashReports, policy.OpenPolicyAsync)).ConfigureAwait(false);
        var navigation = await MainThread.InvokeOnMainThreadAsync(() => Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation).ConfigureAwait(false);
        if (navigation is null)
            return null;

        await MainThread.InvokeOnMainThreadAsync(() => navigation.PushModalAsync(page, true)).ConfigureAwait(false);
        try
        {
            return await page.Result.ConfigureAwait(false);
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => navigation.PopModalAsync(true)).ConfigureAwait(false);
        }
    }
}
