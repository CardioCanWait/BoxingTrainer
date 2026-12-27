using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>Loads and saves the single fine-tuning multiplier for the workout engine's strike-based combination timing.</summary>
public sealed class PerformanceTimeService(ISettings settings)
{
    private const int Unset = -1;

    /// <summary>Returns the saved multiplier and migrates the former base/per-strike values once when needed.</summary>
    public int Handle(GetPerformanceTimeMultiplierQuery query)
    {
        var saved = settings.GetInt(PerformanceTimeSettingsKeys.MultiplierPercent, Unset);
        if (saved != Unset)
        {
            return PerformanceTimeMultiplier.NormalizePercent(saved);
        }

        var legacyBase = settings.GetInt(CallPauseSettingsKeys.BaseMilliseconds, CallPause.DefaultBaseMilliseconds);
        var legacyPerStrike = settings.GetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, CallPause.DefaultPerStrikeMilliseconds);
        if (legacyBase == CallPause.DefaultBaseMilliseconds && legacyPerStrike == CallPause.DefaultPerStrikeMilliseconds)
        {
            return PerformanceTimeMultiplier.DefaultPercent;
        }

        var legacyDefault = CallPause.DefaultBaseMilliseconds + (CallPause.DefaultPerStrikeMilliseconds * 3d);
        var legacySaved = CallPause.NormalizeBaseMilliseconds(legacyBase) + (CallPause.NormalizePerStrikeMilliseconds(legacyPerStrike) * 3d);
        var migrated = PerformanceTimeMultiplier.NormalizePercent((int)Math.Round(
            PerformanceTimeMultiplier.DefaultPercent * legacySaved / legacyDefault, MidpointRounding.AwayFromZero));
        settings.SetInt(PerformanceTimeSettingsKeys.MultiplierPercent, migrated);
        return migrated;
    }

    /// <summary>Stores and returns the normalized performance-time multiplier.</summary>
    public int Handle(SavePerformanceTimeMultiplierCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var percent = PerformanceTimeMultiplier.NormalizePercent(command.Percent);
        settings.SetInt(PerformanceTimeSettingsKeys.MultiplierPercent, percent);
        return percent;
    }
}
