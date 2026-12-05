using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// Turns the engine's <see cref="WorkoutExecutionSnapshot"/> into the localized lines of the workout screen: the big status headline ("Round 2 of 5", "Rest",
/// "Paused"), the smaller position line ("Drill 1 of 3") and the pace label. Resources are read on every call so the lines follow the language chosen at
/// runtime; the numbers come from <see cref="PureActiveWorkoutDisplay"/> and the localized move names of the combination from <see cref="WorkoutTexts.MoveNames"/>, so this class only decides which words go with them.
/// </summary>
public sealed class ActiveWorkoutTexts
{
    /// <summary>The big status headline for the snapshot.</summary>
    public string Headline(WorkoutExecutionSnapshot snapshot, WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(plan);
        return snapshot.State switch
        {
            WorkoutExecutionState.Preparing => AppResources.ActiveWorkoutPhaseGetReady,
            WorkoutExecutionState.Paused => AppResources.ActiveWorkoutPhasePaused,
            WorkoutExecutionState.Resting => AppResources.ActiveWorkoutPhaseRest,
            WorkoutExecutionState.Completed => AppResources.ActiveWorkoutPhaseComplete,
            WorkoutExecutionState.Interrupted => AppResources.ActiveWorkoutPhaseEnded,
            _ => BlockHeadline(snapshot, plan),
        };
    }

    /// <summary>The smaller line under the headline: which round while paused or resting, which drill while training; empty otherwise.</summary>
    public string Detail(WorkoutExecutionSnapshot snapshot, WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(plan);
        if (snapshot.State is WorkoutExecutionState.Paused or WorkoutExecutionState.Resting)
        {
            return RoundLine(snapshot.BlockIndex, plan) ?? string.Empty;
        }

        if (snapshot.State == WorkoutExecutionState.Active && snapshot.DrillIndex >= 0 && snapshot.BlockIndex >= 0)
        {
            var drills = PureWorkoutTimeline.Blocks(plan)[snapshot.BlockIndex].Round.Drills;

            // A position among called combinations says nothing: a round holds spare calls and each lasts a few seconds. Other drills count only each other.
            if (drills[snapshot.DrillIndex].ExecutionMode == DrillExecutionMode.CalledCombination)
            {
                return string.Empty;
            }

            static bool Counted(DrillPlan drill) => drill.ExecutionMode != DrillExecutionMode.CalledCombination;
            return Format(AppResources.ActiveWorkoutDrillFormat, drills.Take(snapshot.DrillIndex + 1).Count(Counted), drills.Count(Counted));
        }

        return string.Empty;
    }

    /// <summary>The pace label, for example "Pace 1.2×".</summary>
    public string Pace(int pacePercent) => Format(AppResources.ActiveWorkoutPaceFormat, PureActiveWorkoutDisplay.PaceText(pacePercent, AppResources.Culture ?? CultureInfo.CurrentUICulture));

    /// <summary>The localized "no workout" message.</summary>
    public string NoWorkout => AppResources.ActiveWorkoutNoWorkout;

    /// <summary>The label of the pause/resume button for the given state.</summary>
    public string PauseResume(bool isPaused) => isPaused ? AppResources.ActiveWorkoutResumeButton : AppResources.ActiveWorkoutPauseButton;

    /// <summary>The label of the skip button, naming what it skips: the rest, the warm-up, the cool-down or otherwise the round.</summary>
    public string Skip(WorkoutExecutionState state, WorkoutBlockKind? kind) => (state, kind) switch
    {
        (WorkoutExecutionState.Resting, _) => AppResources.ActiveWorkoutSkipRestButton,
        (_, WorkoutBlockKind.WarmUp) => AppResources.ActiveWorkoutSkipWarmUpButton,
        (_, WorkoutBlockKind.CoolDown) => AppResources.ActiveWorkoutSkipCoolDownButton,
        _ => AppResources.ActiveWorkoutSkipRoundButton,
    };

    /// <summary>The "end the workout?" question: title, message, confirm and cancel buttons.</summary>
    public (string Title, string Message, string Confirm, string Cancel) EndDialog =>
        (AppResources.ActiveWorkoutEndDialogTitle, AppResources.ActiveWorkoutEndDialogMessage, AppResources.ActiveWorkoutEndDialogConfirm, AppResources.ActiveWorkoutEndDialogCancel);

    /// <summary>The "continue the interrupted workout?" question: title, message, continue and start-over buttons.</summary>
    public (string Title, string Message, string Continue, string StartOver) RecoverDialog =>
        (AppResources.ActiveWorkoutRecoverDialogTitle, AppResources.ActiveWorkoutRecoverDialogMessage, AppResources.ActiveWorkoutRecoverDialogYes, AppResources.ActiveWorkoutRecoverDialogNo);

    private static string BlockHeadline(WorkoutExecutionSnapshot snapshot, WorkoutPlan plan) => snapshot.BlockKind switch
    {
        WorkoutBlockKind.WarmUp => AppResources.ActiveWorkoutPhaseWarmUp,
        WorkoutBlockKind.CoolDown => AppResources.ActiveWorkoutPhaseCoolDown,
        _ => RoundLine(snapshot.BlockIndex, plan) ?? AppResources.ActiveWorkoutPhaseGetReady,
    };

    private static string? RoundLine(int blockIndex, WorkoutPlan plan) =>
        PureActiveWorkoutDisplay.TryGetRound(plan, blockIndex, out var number, out var total) ? Format(AppResources.ActiveWorkoutRoundFormat, number, total) : null;

    private static string Format(string format, params object[] arguments) =>
        string.Format(AppResources.Culture ?? CultureInfo.CurrentUICulture, format, arguments);

    /// <summary>The label of the names-or-numbers button for the style in use.</summary>
    public string CueStyle(TechniqueCueStyle cueStyle) =>
        cueStyle == TechniqueCueStyle.Numbers ? AppResources.WorkoutCueStyleNumbers : AppResources.WorkoutCueStyleNames;
}
