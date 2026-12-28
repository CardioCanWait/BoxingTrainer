using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppCheck.Infrastructure;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;
using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Widgets.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Notifications;
using Ccw.Sports.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.AppCheck;
using Ccw.Foundation;
using Ccw.Foundation.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>
/// Provides app-specific DI wiring for the generated app's own driven adapters.
/// Foundation-level infrastructure is registered separately via
/// <c>Ccw.Foundation.FoundationExtensions.AddFoundation</c>.
/// Generated apps should extend <see cref="AddAppServices"/> with their own driven
/// adapter registrations (API clients, device adapters, etc.).
/// </summary>
public static class CompositionExtensions
{
    /// <summary>
    /// Registers app-owned services that remain outside Foundation after extraction.
    /// Notification use cases, StarterKit's sample rule, App Check device attestation and the new-version feature (<see cref="AppUpdateCompositionExtensions.AddAppUpdate"/>) are registered here;
    /// Foundation's notification module and localized text providers are supplied by the MAUI startup composition.
    /// </summary>
    public static IServiceCollection AddAppServices(
        this IServiceCollection services)
    {
        services.AddAppCheck();
        services.AddSingleton<IAppCheckPort, AppCheckAdapter>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<INotificationRuleType, SampleNotificationRuleType>());
        services.TryAddTransient<NotificationRulesService>();
        services.TryAddTransient<NotificationStatusService>();
        services.TryAddTransient<NotificationRunService>();
        services.AddAppUpdate();
        AddWidgets(services);
        AddUserData(services);
        AddWorkoutExecution(services);
        services.AddAdaptationFeature();
        // The active bundled pack is supplied by data; platform roots supply players that resolve its opaque voice id.
        services.TryAddSingleton<IAudioManifestPort, BundledVoicePackAudioManifestAdapter>();
        services.AddWorkoutPlanningFeature();
        services.AddHomeFeature();
        return services;
    }

    /// <summary>
    /// Registers the widget feature: the pin and appearance use cases and no-op platform ports. TryAdd keeps a platform composition root's real adapters
    /// (registered before or after) in place, so heads without widgets still resolve every widget dependency.
    /// </summary>
    private static void AddWidgets(IServiceCollection services)
    {
        services.TryAddSingleton<WidgetPinService>();
        services.TryAddSingleton<WidgetAppearanceService>();
        services.TryAddSingleton<IWidgetPinPort, NoOpWidgetPinAdapter>();
        services.TryAddSingleton<IWidgetUpdaterPort, NoOpWidgetUpdaterAdapter>();
    }

    /// <summary>
    /// Registers the on-device user-data feature: file-backed stores for preferences, workout history and favourite workouts (all inside the app's
    /// private data folder, fully offline) and the use-case services over them. The storage location is resolved lazily on first use because the
    /// platform's app-data folder is only available at runtime on a device head.
    /// </summary>
    private static void AddUserData(IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(_ => UserDataStorageLocation.ForAppData());
        services.TryAddSingleton<IUserPreferencesPort, UserPreferencesAdapter>();
        services.TryAddSingleton<IWorkoutHistoryPort, WorkoutHistoryAdapter>();
        services.TryAddSingleton<IFavoriteWorkoutsPort, FavoriteWorkoutsAdapter>();
        services.TryAddSingleton<IWorkoutCheckpointPort, WorkoutCheckpointAdapter>();
        services.TryAddSingleton<UserPreferencesService>();
        services.TryAddSingleton<WorkoutHistoryService>();
        services.TryAddSingleton<FavoriteWorkoutsService>();
    }

    /// <summary>
    /// Registers the workout runtime: the shared audio scheduler (one queue for the whole app, hence a singleton), the registry of the running
    /// workout and the execution, live-control and recovery services. The audio ports (<c>IAudioPlayerPort</c>, <c>IAudioManifestPort</c>) are
    /// supplied by the platform audio composition (not part of the shared root); until a head registers them, resolving these services throws, so a missing
    /// voice adapter fails loudly the first time a workout is requested instead of running silently.
    /// </summary>
    private static void AddWorkoutExecution(IServiceCollection services)
    {
        services.TryAddSingleton<AudioInstructionService>();
        services.TryAddSingleton<VoiceCueStyleService>();
        services.TryAddSingleton<FighterStanceService>();
        services.TryAddSingleton<WarmUpDrawService>();
        services.TryAddSingleton<WarmUpExplanationService>();
        services.TryAddSingleton<CommandSpacingService>();
        services.TryAddSingleton<PerformanceTimeService>();
        services.TryAddSingleton<VoiceSpeedService>();
        services.TryAddSingleton<VoiceSelectionService>();
        services.TryAddSingleton<CombinationCueSelectionService>();
        services.TryAddSingleton<CombinationCuePreviewService>();
        services.TryAddSingleton<VoiceSampleService>();
        services.TryAddSingleton<ActiveWorkoutRegistry>();
        services.TryAddSingleton<WorkoutExecutionService>();
        services.TryAddSingleton<WorkoutControlService>();
        services.TryAddSingleton<WorkoutCueStyleService>();
        services.TryAddSingleton<WorkoutSettingsRefreshService>();
        services.TryAddSingleton<WorkoutRecoveryService>();
    }

}
