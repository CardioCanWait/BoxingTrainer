using System.Globalization;
using Ccw.Foundation.Abstractions;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Review.Infrastructure;

/// <summary>
/// Supplies the DevConsole's AppReview page with the app's current review eligibility state
/// by reading from the same preference keys that <see cref="Services.AppReviewRecordingService"/>
/// and <see cref="Services.AppReviewEligibilityService"/> write to.
/// Registered via <see cref="Ccw.Foundation.FoundationOptions.DevConsoleReviewInfoProvider"/>.
/// </summary>
public sealed class AppReviewInfoProvider : IDevConsoleReviewInfoProvider
{
    private readonly ISettings _settings;

    public AppReviewInfoProvider(ISettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public int OpenCount => _settings.GetInt(AppReviewKeys.OpenCountKey, 0);

    public DateTimeOffset? FirstOpenDate
    {
        get
        {
            var raw = _settings.GetString(AppReviewKeys.FirstOpenUtcKey, string.Empty);
            return DateTimeOffset.TryParseExact(raw, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var d) ? d : null;
        }
    }

    public DateTimeOffset? CooldownUntil
    {
        get
        {
            var raw = _settings.GetString(AppReviewKeys.CooldownUntilUtcKey, string.Empty);
            return DateTimeOffset.TryParseExact(raw, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var d) ? d : null;
        }
    }

    public bool IsEligible
    {
        get
        {
            if (OpenCount < AppReviewKeys.MinOpenCount)
                return false;

            var firstOpen = FirstOpenDate;
            if (firstOpen is null)
                return false;

            if ((DateTimeOffset.UtcNow - firstOpen.Value).TotalDays < AppReviewKeys.MinDaysSinceFirstOpen)
                return false;

            var cooldown = CooldownUntil;
            if (cooldown is not null && DateTimeOffset.UtcNow < cooldown.Value)
                return false;

            return true;
        }
    }

    public Task MakeEligibleAsync()
    {
        _settings.SetInt(AppReviewKeys.OpenCountKey, AppReviewKeys.MinOpenCount);
        var pastFirstOpen = DateTimeOffset.UtcNow.AddDays(-(AppReviewKeys.MinDaysSinceFirstOpen + 1));
        _settings.SetString(AppReviewKeys.FirstOpenUtcKey,
            pastFirstOpen.ToString("O", CultureInfo.InvariantCulture));
        _settings.SetString(AppReviewKeys.CooldownUntilUtcKey, string.Empty);
        return Task.CompletedTask;
    }

    public Task ResetAsync()
    {
        _settings.SetInt(AppReviewKeys.OpenCountKey, 0);
        _settings.SetString(AppReviewKeys.FirstOpenUtcKey, string.Empty);
        _settings.SetString(AppReviewKeys.CooldownUntilUtcKey, string.Empty);
        return Task.CompletedTask;
    }
}
