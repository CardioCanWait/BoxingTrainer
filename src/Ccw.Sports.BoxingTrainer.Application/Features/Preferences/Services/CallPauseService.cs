using Ccw.Foundation.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>Loads and saves the silence after a called combination in app settings; a workout reads it when it starts and again when settings change.</summary>
public sealed class CallPauseService(ISettings settings)
{
    /// <summary>Returns the saved pause, or the defaults when it has not been set.</summary>
    public CallPause Handle(GetCallPauseQuery query) => new(
        CallPause.NormalizeBaseMilliseconds(settings.GetInt(CallPauseSettingsKeys.BaseMilliseconds, CallPause.DefaultBaseMilliseconds)),
        CallPause.NormalizePerStrikeMilliseconds(settings.GetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, CallPause.DefaultPerStrikeMilliseconds)));

    /// <summary>Stores and returns the base pause after clamping and snapping it to its slider.</summary>
    public int Handle(SaveCallPauseBaseCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var milliseconds = CallPause.NormalizeBaseMilliseconds(command.Milliseconds);
        settings.SetInt(CallPauseSettingsKeys.BaseMilliseconds, milliseconds);
        return milliseconds;
    }

    /// <summary>Stores and returns the extra pause per strike after clamping and snapping it to its slider.</summary>
    public int Handle(SaveCallPausePerStrikeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var milliseconds = CallPause.NormalizePerStrikeMilliseconds(command.Milliseconds);
        settings.SetInt(CallPauseSettingsKeys.PerStrikeMilliseconds, milliseconds);
        return milliseconds;
    }
}
