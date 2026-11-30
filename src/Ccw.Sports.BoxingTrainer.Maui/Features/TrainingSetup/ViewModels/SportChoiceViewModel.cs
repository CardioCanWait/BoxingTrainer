using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

/// <summary>
/// The choice of the combat sports the user trains, shared by the setup tour and the training settings page. At least one sport stays selected. Every change is
/// saved through <see cref="UserPreferencesService"/>, one after another so the latest choice wins; when it cannot be saved the stored choice is shown again. When the
/// choices cannot be loaded the screen offers to try again.
/// </summary>
public partial class SportChoiceViewModel(UserPreferencesService preferences, WorkoutTexts texts, IAppLogger logger) : ObservableObject
{
    private const string LogCategory = "SportChoice";

    private IReadOnlyList<CombatSport> _saved = [];
    private IReadOnlyList<CombatSport> _picked = [];
    private Task _saving = Task.CompletedTask;
    private int _picks;

    [ObservableProperty]
    private IReadOnlyList<SportOption> options = [];

    [ObservableProperty]
    private bool hasSaveFailed;

    [ObservableProperty]
    private bool hasLoadFailed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        HasSaveFailed = false;
        HasLoadFailed = false;
        try
        {
            UserPreferences stored;
            int seen;
            do
            {
                // A change made while the choices are read would be overwritten by the older answer, so they are read again.
                seen = _picks;
                await _saving;
                stored = await preferences.Handle(new GetUserPreferencesQuery(), CancellationToken.None);
            }
            while (seen != _picks);

            _saved = _picked = stored.Sports;
            Options = texts.CreateSportOptions(Enum.GetValues<CombatSport>(), _picked.Contains);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading the chosen sports failed.", exception);
            Options = [];
            HasLoadFailed = true;
        }
    }

    /// <summary>Completes when every sport change made so far has been saved or has failed.</summary>
    public Task PendingSave => _saving;

    /// <summary>Applies the selection state the control gave <paramref name="option"/>.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleAsync(SportOption? option)
    {
        if (option is null)
        {
            return Task.CompletedTask;
        }

        var changed = PureSportSelection.Toggle(_picked, option.Sport, option.IsSelected);
        if (changed.SequenceEqual(_picked))
        {
            // Nothing to save; this also selects the last sport again when the user cleared it.
            option.IsSelected = _picked.Contains(option.Sport);
            return Task.CompletedTask;
        }

        logger.Info(LogCategory, $"UserAction: ToggleSport {option.Sport} {option.IsSelected}");
        _picked = changed;
        HasSaveFailed = false;
        _picks++;
        _saving = SaveAsync(_saving, changed);
        return _saving;
    }

    private async Task SaveAsync(Task previous, IReadOnlyList<CombatSport> sports)
    {
        await previous;
        try
        {
            await preferences.Handle(new SetSportsCommand(sports), CancellationToken.None);
            _saved = sports;
            HasSaveFailed = false;
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Saving the chosen sports failed.", exception);
            HasSaveFailed = true;
            if (ReferenceEquals(_picked, sports))
            {
                _picked = _saved;
                foreach (var option in Options)
                {
                    option.IsSelected = _saved.Contains(option.Sport);
                }
            }
        }
    }
}
