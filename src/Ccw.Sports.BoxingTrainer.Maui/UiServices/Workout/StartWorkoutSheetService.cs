using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single entry point every list and card calls when a workout is tapped: it opens the shared "Start Workout" pop-up (warm-up and cool-down switches, Start,
/// Customize, See Summary) through <see cref="IAppNavigationService"/>. Fresh workouts use the current warm-up draw; saved favorites preserve their exact snapshot
/// and show optional-block switches from that snapshot. Keeping the call here means
/// no list knows how the pop-up looks or what its buttons do, so all of them behave identically.
/// </summary>
public sealed class StartWorkoutSheetService(
    IAppNavigationService navigation,
    WorkoutLaunchService launcher,
    UserPreferencesService preferences,
    WorkoutTexts texts,
    IAppLogger logger,
    CuratedCatalogService curated,
    WorkoutCatalogService catalog)
{
    private const string LogCategory = "StartWorkoutSheet";

    /// <summary>Opens the pop-up for a workout.</summary>
    /// <param name="title">The localized workout title shown at the top.</param>
    /// <param name="subtitle">The localized summary line shown under the title.</param>
    /// <param name="plan">The workout the actions work on.</param>
    public Task ShowAsync(string title, string subtitle, WorkoutPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(plan);
        return OpenAsync(title, subtitle, plan, preservePlan: false);
    }

    /// <summary>Opens a saved favorite without regenerating its plan; the switches reflect the saved optional blocks.</summary>
    public Task ShowSavedAsync(string title, string subtitle, WorkoutPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(plan);
        return OpenAsync(title, subtitle, plan, preservePlan: true);
    }

    /// <summary>Opens the Home chooser with matching cached authored workouts and a newly generated option.</summary>
    public async Task ShowHomeAsync(WorkoutPlan proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        var choices = new List<WorkoutChoice>();
        try
        {
            var authored = await curated.Handle(new GetCuratedWorkoutsQuery()).ConfigureAwait(true);
            choices.AddRange(authored.Select(item => item.Plan)
                .Where(plan => plan.Sport == proposal.Sport && plan.Objective == proposal.Objective)
                .Select(plan => new WorkoutChoice(texts.AuthoredWorkoutName(plan), texts.ChooserSummary(plan), plan)));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, "Loading cached Home workouts failed; randomized generation remains available.", exception);
        }

        choices.Add(new WorkoutChoice(AppResources.RandomizedWorkout, AppResources.HomeRandomWorkoutDetails, proposal, IsRandom: true));
        var initial = choices.FirstOrDefault(item => !item.IsRandom && item.Plan.Id == proposal.Id) ?? choices[0];
        async Task<WorkoutPlan> GenerateRandomAsync()
        {
            var recipe = catalog.Handle(new GetTemplateCatalogQuery()).FirstOrDefault(item => item.Objective == proposal.Objective)
                ?? throw new InvalidOperationException($"No workout template is available for {proposal.Objective}.");
            var generated = await catalog.Handle(new PlanTemplateWorkoutQuery(recipe.Id, proposal.Sport)).ConfigureAwait(true);
            var current = UserPreferences.Default;
            try
            {
                current = await preferences.Handle(new GetUserPreferencesQuery()).ConfigureAwait(true);
            }
            catch (UserDataStoreException exception)
            {
                logger.Error(LogCategory, "The current Home workout preferences could not be read; defaults will be used.", exception);
            }

            return launcher.WithCurrentWarmUp(generated, current.ExcludedTechniqueIds);
        }

        Func<Task<WorkoutPlan>> factory = GenerateRandomAsync;
        await OpenAsync(texts.ObjectiveName(proposal.Objective), initial.Subtitle, initial.Plan, preservePlan: false, choices, factory).ConfigureAwait(true);
    }

    private async Task OpenAsync(string title, string subtitle, WorkoutPlan plan, bool preservePlan, IReadOnlyList<WorkoutChoice>? choices = null, Func<Task<WorkoutPlan>>? randomPlanFactory = null)
    {
        var choice = UserPreferences.Default;
        var preferencesLoaded = false;
        try
        {
            choice = await preferences.Handle(new GetUserPreferencesQuery()).ConfigureAwait(true);
            preferencesLoaded = true;
        }
        catch (UserDataStoreException exception)
        {
            logger.Error(LogCategory, "The warm-up and cool-down choice could not be read.", exception);
        }

        if (choices is not null && preferencesLoaded && !choice.Sports.Contains(plan.Sport))
        {
            // A Home card may still be visible after its sport was disabled in Settings. Do not expose a cached plan as startable.
            choices = choices.Where(item => item.IsRandom).ToArray();
            if (choices.Count > 0)
            {
                plan = choices[0].Plan;
                subtitle = choices[0].Subtitle;
            }
        }

        if (preservePlan)
        {
            choice = choice.WithOptionalBlocks(plan.WarmUp is not null, plan.CoolDown is not null);
        }
        else
        {
            // Fresh workouts use the current warm-up draw; stored workouts may still carry a fighting cool-down.
            if (choices is null)
            {
                var stored = plan;
                plan = launcher.WithCurrentWarmUp(stored, choice.ExcludedTechniqueIds);
                // The caller summarised the replacement without the user's exclusions, which can shorten it.
                subtitle = subtitle == texts.Summary(stored) ? texts.Summary(plan)
                    : subtitle == texts.SportSummary(stored) ? texts.SportSummary(plan)
                    : subtitle;
            }
            else
            {
                var selectedIndex = Array.FindIndex(choices.ToArray(), item => ReferenceEquals(item.Plan, plan) || item.Plan.Id == plan.Id);
                choices = choices.Select(item =>
                {
                    var refreshed = launcher.WithCurrentWarmUp(item.Plan, choice.ExcludedTechniqueIds);
                    var detail = item.IsRandom ? item.Subtitle : texts.ChooserSummary(refreshed);
                    return item with { Plan = refreshed, Subtitle = detail };
                }).ToArray();
                if (selectedIndex >= 0)
                {
                    plan = choices[selectedIndex].Plan;
                    subtitle = choices[selectedIndex].Subtitle;
                }
            }
        }

        var closer = new PopupCloser();
        var sheet = new StartWorkoutSheetViewModel(title, subtitle, plan, choice, launcher, navigation, preferences, texts, closer, logger, choices, randomPlanFactory);
        await navigation.ShowStartWorkoutSheetAsync(sheet, closer).ConfigureAwait(true);
    }
}
