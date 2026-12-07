// NOTE: This hand-written accessor is a temporary scaffold — it satisfies the arch tests
// until Task 12 runs ResXFileCodeGenerator (Visual Studio) to produce AppResources.Designer.cs.
// Once AppResources.Designer.cs is generated, DELETE this file to avoid a compile-time
// duplicate class error.
using System.Globalization;
using System.Resources;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// Provides strongly-typed access to localized application resources from Resources/Strings/AppResources.resx.
/// </summary>
public static class AppResources
{
    private static readonly ResourceManager ResourceManager =
        new("Ccw.Sports.BoxingTrainer.Maui.Resources.Strings.AppResources", typeof(AppResources).Assembly);

    private static CultureInfo? _culture;

    /// <summary>Gets or sets the culture used for resource lookups. Null means the current UI culture is used.</summary>
    public static CultureInfo? Culture
    {
        get => _culture;
        set => _culture = value;
    }

    private static string Get(string key) =>
        ResourceManager.GetString(key, _culture) ?? key;

    // ═══ Main Page ═══
    public static string MainPageHeading => Get(nameof(MainPageHeading));
    public static string OpenDevConsoleButton => Get(nameof(OpenDevConsoleButton));


    // ═══ What's New ═══
    public static string WhatsNewTitle => Get(nameof(WhatsNewTitle));
    public static string WhatsNewDismissButton => Get(nameof(WhatsNewDismissButton));
    public static string WhatsNewShowPreviousChanges => Get(nameof(WhatsNewShowPreviousChanges));

    // ═══ Ad Prompt ═══
    public static string AdLoadingMessage => Get(nameof(AdLoadingMessage));

    // ═══ Privacy & Telemetry ═══
    public static string TelemetryOptOutTitle => Get(nameof(TelemetryOptOutTitle));
    public static string TelemetryOptOutMessage => Get(nameof(TelemetryOptOutMessage));
    public static string TelemetryOptOutAllow => Get(nameof(TelemetryOptOutAllow));
    public static string TelemetryOptOutDeny => Get(nameof(TelemetryOptOutDeny));
    public static string HuaweiConsentTitle => Get(nameof(HuaweiConsentTitle));
    public static string HuaweiConsentMessage => Get(nameof(HuaweiConsentMessage));
    public static string HuaweiConsentAllow => Get(nameof(HuaweiConsentAllow));
    public static string HuaweiConsentDeny => Get(nameof(HuaweiConsentDeny));
    public static string HuaweiTelemetryConsentTitle => Get(nameof(HuaweiTelemetryConsentTitle));
    public static string HuaweiTelemetryConsentMessage => Get(nameof(HuaweiTelemetryConsentMessage));
    public static string AboutMoreApps => Get(nameof(AboutMoreApps));
    public static string ChangesHeading => Get(nameof(ChangesHeading));
    public static string ChangesEmpty => Get(nameof(ChangesEmpty));
    /// <summary>Heading of the new version pop-up.</summary>
    public static string UpdateAvailableTitle => Get(nameof(UpdateAvailableTitle));
    /// <summary>Required-update notice that tells users they must update before continuing to use the app.</summary>
    public static string RequiredUpdateMessage => Get(nameof(RequiredUpdateMessage));
    /// <summary>Gold Update badge label and pop-up button that opens the store.</summary>
    public static string UpdateButton => Get(nameof(UpdateButton));
    /// <summary>Pop-up button that closes it without updating.</summary>
    public static string UpdateLaterButton => Get(nameof(UpdateLaterButton));
    /// <summary>Message when the store could not be opened.</summary>
    public static string UpdateStoreUnavailable => Get(nameof(UpdateStoreUnavailable));
    /// <summary>"Version {0}" heading of a released version in the pop-up.</summary>
    public static string UpdateVersionHeading => Get(nameof(UpdateVersionHeading));
    /// <summary>Screen reader description of the Update badge.</summary>
    public static string UpdateBadgeDescription => Get(nameof(UpdateBadgeDescription));
    public static string WhatsNewLink => Get(nameof(WhatsNewLink));
    public static string AboutAndPrivacyLink => Get(nameof(AboutAndPrivacyLink));
    public static string AboutTab => Get(nameof(AboutTab));
    public static string PrivacyTab => Get(nameof(PrivacyTab));
    public static string AboutPublisherLink => Get(nameof(AboutPublisherLink));
    public static string AboutVersionFormat => Get(nameof(AboutVersionFormat));
    public static string AdaptPrivacySettingsButton => Get(nameof(AdaptPrivacySettingsButton));
    public static string PrivacySettingsUnavailableMessage => Get(nameof(PrivacySettingsUnavailableMessage));
    public static string PrivacySettingsLink => Get(nameof(PrivacySettingsLink));
    public static string PrivacySettingsAdsPersonalization => Get(nameof(PrivacySettingsAdsPersonalization));
    public static string PrivacyPolicyPromptTitle => Get(nameof(PrivacyPolicyPromptTitle));
    public static string PrivacyPolicyPromptMessage => Get(nameof(PrivacyPolicyPromptMessage));
    public static string PrivacyPolicyPromptLink => Get(nameof(PrivacyPolicyPromptLink));
    public static string PrivacyPolicyPromptAgreePersonalized => Get(nameof(PrivacyPolicyPromptAgreePersonalized));
    public static string PrivacyPolicyPromptAgreeBasic => Get(nameof(PrivacyPolicyPromptAgreeBasic));
    public static string PrivacyPolicyPromptCrashReports => Get(nameof(PrivacyPolicyPromptCrashReports));
    public static string SaveSettingsButton => Get(nameof(SaveSettingsButton));

    // ═══ Language & Settings ═══
    public static string LanguageSettingsLink => Get(nameof(LanguageSettingsLink));
    public static string PickLanguageLabel => Get(nameof(PickLanguageLabel));
    public static string LanguagePickerSearchPlaceholder => Get(nameof(LanguagePickerSearchPlaceholder));
    public static string LanguagePickerSystemDefault => Get(nameof(LanguagePickerSystemDefault));
    public static string CancelButton => Get(nameof(CancelButton));
    public static string LanguageSavedTitle => Get(nameof(LanguageSavedTitle));
    public static string LanguageSavedMessage => Get(nameof(LanguageSavedMessage));
    public static string LanguageSavedOk => Get(nameof(LanguageSavedOk));

    // ═══ Notifications ═══
    public static string NotificationsLink => Get(nameof(NotificationsLink));
    public static string NotificationsTitle => Get(nameof(NotificationsTitle));
    public static string NotificationsDescription => Get(nameof(NotificationsDescription));
    public static string SampleNotificationRuleLabel => Get(nameof(SampleNotificationRuleLabel));
    public static string SampleNotificationRuleDescription => Get(nameof(SampleNotificationRuleDescription));
    public static string NotificationPermissionGranted => Get(nameof(NotificationPermissionGranted));
    public static string NotificationPermissionNotDetermined => Get(nameof(NotificationPermissionNotDetermined));
    public static string NotificationPermissionDenied => Get(nameof(NotificationPermissionDenied));
    public static string NotificationPermissionUnavailable => Get(nameof(NotificationPermissionUnavailable));
    public static string NotificationChannelName => Get(nameof(NotificationChannelName));
    public static string NotificationChannelDescription => Get(nameof(NotificationChannelDescription));
    public static string SampleNotificationTitle => Get(nameof(SampleNotificationTitle));
    public static string SampleNotificationBody => Get(nameof(SampleNotificationBody));
    public static string OpenNotificationSettings => Get(nameof(OpenNotificationSettings));
    public static string NotificationRulesEmptyState => Get(nameof(NotificationRulesEmptyState));
    public static string AddWidgetButton => Get(nameof(AddWidgetButton));
    public static string WidgetGalleryTitle => Get(nameof(WidgetGalleryTitle));
    public static string WidgetGalleryIntro => Get(nameof(WidgetGalleryIntro));
    public static string WidgetGalleryResizeHint => Get(nameof(WidgetGalleryResizeHint));
    public static string WidgetSettingsTitle => Get(nameof(WidgetSettingsTitle));
    public static string AutoRefreshLabel => Get(nameof(AutoRefreshLabel));
    public static string WorkoutCueStyleCaption => Get(nameof(WorkoutCueStyleCaption));
    public static string WorkoutCueStyleNames => Get(nameof(WorkoutCueStyleNames));
    public static string WorkoutCueStyleNumbers => Get(nameof(WorkoutCueStyleNumbers));
    public static string WorkoutCueStyleDescription => Get(nameof(WorkoutCueStyleDescription));
    public static string OnboardingWelcomeTitle => Get(nameof(OnboardingWelcomeTitle));
    public static string OnboardingWelcomeText => Get(nameof(OnboardingWelcomeText));
    public static string OnboardingWelcomeQuickNote => Get(nameof(OnboardingWelcomeQuickNote));
    public static string OnboardingSportsTitle => Get(nameof(OnboardingSportsTitle));
    public static string OnboardingSportsText => Get(nameof(OnboardingSportsText));
    public static string OnboardingWorkoutTitle => Get(nameof(OnboardingWorkoutTitle));
    public static string OnboardingToggleText => Get(nameof(OnboardingToggleText));
    public static string OnboardingSettingsText => Get(nameof(OnboardingSettingsText));
    public static string OnboardingSkip => Get(nameof(OnboardingSkip));
    public static string OnboardingBack => Get(nameof(OnboardingBack));
    public static string OnboardingNext => Get(nameof(OnboardingNext));
    public static string OnboardingStart => Get(nameof(OnboardingStart));
    public static string TrainingSettingsTitle => Get(nameof(TrainingSettingsTitle));
    public static string SportsHeading => Get(nameof(SportsHeading));
    public static string SportsPickHint => Get(nameof(SportsPickHint));
    public static string CoachModeHeading => Get(nameof(CoachModeHeading));
    public static string CoachModeNames => Get(nameof(CoachModeNames));
    public static string CoachModeNumbers => Get(nameof(CoachModeNumbers));
    public static string PunchGuideButton => Get(nameof(PunchGuideButton));
    public static string CoachVoiceHeading => Get(nameof(CoachVoiceHeading));
    public static string CoachPlaySample => Get(nameof(CoachPlaySample));
    public static string PunchGuideClose => Get(nameof(PunchGuideClose));
    public static string VoiceCuesPunchGuideHeading => Get(nameof(VoiceCuesPunchGuideHeading));
    public static string PunchJabLeftDescription => Get(nameof(PunchJabLeftDescription));
    public static string PunchJabRightDescription => Get(nameof(PunchJabRightDescription));
    public static string PunchCrossLeftDescription => Get(nameof(PunchCrossLeftDescription));
    public static string PunchCrossRightDescription => Get(nameof(PunchCrossRightDescription));
    public static string PunchHookLeftDescription => Get(nameof(PunchHookLeftDescription));
    public static string PunchHookRightDescription => Get(nameof(PunchHookRightDescription));
    public static string PunchUppercutLeftDescription => Get(nameof(PunchUppercutLeftDescription));
    public static string PunchUppercutRightDescription => Get(nameof(PunchUppercutRightDescription));
    public static string VoiceCuesSideHint => Get(nameof(VoiceCuesSideHint));
    public static string VoiceCuesSideHintSouthpaw => Get(nameof(VoiceCuesSideHintSouthpaw));
    public static string StanceHeading => Get(nameof(StanceHeading));
    public static string WarmUpExplanationSwitch => Get(nameof(WarmUpExplanationSwitch));
    public static string WarmUpExplanationHint => Get(nameof(WarmUpExplanationHint));
    public static string OnboardingStanceTitle => Get(nameof(OnboardingStanceTitle));
    public static string OnboardingStanceText => Get(nameof(OnboardingStanceText));
    public static string StanceOrthodoxName => Get(nameof(StanceOrthodoxName));
    public static string StanceOrthodoxDescription => Get(nameof(StanceOrthodoxDescription));
    public static string StanceSouthpawName => Get(nameof(StanceSouthpawName));
    public static string StanceSouthpawDescription => Get(nameof(StanceSouthpawDescription));
    public static string RefreshIntervalFormat => Get(nameof(RefreshIntervalFormat));
    public static string AppearanceLabel => Get(nameof(AppearanceLabel));
    public static string BackgroundColorLabel => Get(nameof(BackgroundColorLabel));
    public static string PaletteInstructions => Get(nameof(PaletteInstructions));
    public static string TransparencyFormat => Get(nameof(TransparencyFormat));
    public static string WidgetSettingsSavedMessage => Get(nameof(WidgetSettingsSavedMessage));
    public static string WidgetPreviewSampleText => Get(nameof(WidgetPreviewSampleText));
    public static string AppleWidgetSystemAppearance => Get(nameof(AppleWidgetSystemAppearance));
    public static string AppleWidgetCustomColor => Get(nameof(AppleWidgetCustomColor));
    public static string AppleWidgetSystemPreview => Get(nameof(AppleWidgetSystemPreview));
    public static string AppleWidgetInstructions => Get(nameof(AppleWidgetInstructions));
    public static string AndroidWidgetInstructions => Get(nameof(AndroidWidgetInstructions));
    public static string WidgetsUnavailableMessage => Get(nameof(WidgetsUnavailableMessage));
    public static string WidgetInstructionsDismiss => Get(nameof(WidgetInstructionsDismiss));
    public static string WidgetsLink => Get(nameof(WidgetsLink));
    public static string WidgetSampleName => Get(nameof(WidgetSampleName));
    public static string WidgetSampleDescription => Get(nameof(WidgetSampleDescription));

    // ═══ Home and workout texts ═══
    public static string HomeTitle => Get(nameof(HomeTitle));
    public static string HomeGoalsHeading => Get(nameof(HomeGoalsHeading));
    public static string HomeGoalHighIntensityTitle => Get(nameof(HomeGoalHighIntensityTitle));
    public static string HomeGoalOxygenTitle => Get(nameof(HomeGoalOxygenTitle));
    public static string HomeGoalTechniqueDescription => Get(nameof(HomeGoalTechniqueDescription));
    public static string HomeGoalCoordinationDescription => Get(nameof(HomeGoalCoordinationDescription));
    public static string HomeGoalHighIntensityDescription => Get(nameof(HomeGoalHighIntensityDescription));
    public static string HomeGoalOxygenDescription => Get(nameof(HomeGoalOxygenDescription));
    public static string HomeRecommendedHeading => Get(nameof(HomeRecommendedHeading));
    public static string HomeStartButton => Get(nameof(HomeStartButton));
    public static string HomeLoadFailed => Get(nameof(HomeLoadFailed));
    public static string HomeRetryButton => Get(nameof(HomeRetryButton));
    public static string WorkoutSummaryFormat => Get(nameof(WorkoutSummaryFormat));
    public static string ObjectiveTechnique => Get(nameof(ObjectiveTechnique));
    public static string ObjectiveCoordination => Get(nameof(ObjectiveCoordination));
    public static string ObjectiveSpeed => Get(nameof(ObjectiveSpeed));
    public static string ObjectivePower => Get(nameof(ObjectivePower));
    public static string ObjectiveAerobic => Get(nameof(ObjectiveAerobic));
    public static string ObjectiveHighIntensity => Get(nameof(ObjectiveHighIntensity));
    public static string ObjectiveFight => Get(nameof(ObjectiveFight));
    public static string ObjectiveMixed => Get(nameof(ObjectiveMixed));
    public static string ReasonFirstSession => Get(nameof(ReasonFirstSession));
    public static string ReasonNotTrainedYet => Get(nameof(ReasonNotTrainedYet));
    public static string ReasonLongestSinceTrained => Get(nameof(ReasonLongestSinceTrained));
    public static string ActiveWorkoutTitle => Get(nameof(ActiveWorkoutTitle));

    // ═══ Template catalog, curated, favorites and history ═══
    public static string TabTemplates => Get(nameof(TabTemplates));
    public static string TabCurated => Get(nameof(TabCurated));
    public static string TabFavorites => Get(nameof(TabFavorites));
    public static string TabHistory => Get(nameof(TabHistory));
    public static string GroupTechnique => Get(nameof(GroupTechnique));
    public static string GroupSpeed => Get(nameof(GroupSpeed));
    public static string GroupConditioning => Get(nameof(GroupConditioning));
    public static string GroupFighting => Get(nameof(GroupFighting));
    public static string TemplateTechniqueBasicsName => Get(nameof(TemplateTechniqueBasicsName));
    public static string TemplateTechniqueBasicsDescription => Get(nameof(TemplateTechniqueBasicsDescription));
    public static string TemplateCoordinationFlowName => Get(nameof(TemplateCoordinationFlowName));
    public static string TemplateCoordinationFlowDescription => Get(nameof(TemplateCoordinationFlowDescription));
    public static string TemplatePowerRoundsName => Get(nameof(TemplatePowerRoundsName));
    public static string TemplatePowerRoundsDescription => Get(nameof(TemplatePowerRoundsDescription));
    public static string TemplateAerobicBaseName => Get(nameof(TemplateAerobicBaseName));
    public static string TemplateAerobicBaseDescription => Get(nameof(TemplateAerobicBaseDescription));
    public static string TemplateIntervalBurnerName => Get(nameof(TemplateIntervalBurnerName));
    public static string TemplateIntervalBurnerDescription => Get(nameof(TemplateIntervalBurnerDescription));
    public static string TemplateFightSimulationName => Get(nameof(TemplateFightSimulationName));
    public static string TemplateFightSimulationDescription => Get(nameof(TemplateFightSimulationDescription));
    public static string CuratedEmpty => Get(nameof(CuratedEmpty));
    public static string CuratedEmptyForSports => Get(nameof(CuratedEmptyForSports));
    public static string CuratedShowAllSports => Get(nameof(CuratedShowAllSports));
    public static string CatalogSportSwitchDescription => Get(nameof(CatalogSportSwitchDescription));
    public static string SportBoxing => Get(nameof(SportBoxing));
    public static string SportKickboxing => Get(nameof(SportKickboxing));
    public static string SportMuayThai => Get(nameof(SportMuayThai));
    public static string WorkoutSportSummaryFormat => Get(nameof(WorkoutSportSummaryFormat));
    public static string ChoiceSaveFailed => Get(nameof(ChoiceSaveFailed));
    public static string FavoriteToggleDescription => Get(nameof(FavoriteToggleDescription));
    public static string FavoritesEmpty => Get(nameof(FavoritesEmpty));
    public static string FavoriteRemoveButton => Get(nameof(FavoriteRemoveButton));
    public static string HistoryEmpty => Get(nameof(HistoryEmpty));
    public static string HistoryStatusCompleted => Get(nameof(HistoryStatusCompleted));
    public static string HistoryStatusEndedEarly => Get(nameof(HistoryStatusEndedEarly));
    public static string HistoryEntryFormat => Get(nameof(HistoryEntryFormat));

    // ═══ Customization ═══
    public static string CustomizeTitle => Get(nameof(CustomizeTitle));
    public static string CustomizeObjectiveLabel => Get(nameof(CustomizeObjectiveLabel));
    public static string CustomizeRoundsFormat => Get(nameof(CustomizeRoundsFormat));
    public static string CustomizeRestFormat => Get(nameof(CustomizeRestFormat));
    public static string CustomizeRoundsLabel => Get(nameof(CustomizeRoundsLabel));
    public static string CustomizeRoundLengthLabel => Get(nameof(CustomizeRoundLengthLabel));
    public static string PickerMinutesLabel => Get(nameof(PickerMinutesLabel));
    public static string PickerSecondsLabel => Get(nameof(PickerSecondsLabel));
    public static string CustomizeEditAccept => Get(nameof(CustomizeEditAccept));
    public static string CustomizeRestLabel => Get(nameof(CustomizeRestLabel));
    public static string CustomizeIncludeHeading => Get(nameof(CustomizeIncludeHeading));
    public static string CustomizeIncludeKicks => Get(nameof(CustomizeIncludeKicks));
    public static string CustomizeIncludeKnees => Get(nameof(CustomizeIncludeKnees));
    public static string CustomizeIncludeElbows => Get(nameof(CustomizeIncludeElbows));
    public static string CustomizeIncludeDefense => Get(nameof(CustomizeIncludeDefense));
    public static string CustomizeStartButton => Get(nameof(CustomizeStartButton));
    public static string CustomizeFailed => Get(nameof(CustomizeFailed));

    // ═══ Active workout screen ═══
    public static string ActiveWorkoutPhaseGetReady => Get(nameof(ActiveWorkoutPhaseGetReady));
    public static string ActiveWorkoutPhaseWarmUp => Get(nameof(ActiveWorkoutPhaseWarmUp));
    public static string ActiveWorkoutRoundFormat => Get(nameof(ActiveWorkoutRoundFormat));
    public static string ActiveWorkoutPhaseRest => Get(nameof(ActiveWorkoutPhaseRest));
    public static string ActiveWorkoutPhaseCoolDown => Get(nameof(ActiveWorkoutPhaseCoolDown));
    public static string ActiveWorkoutPhasePaused => Get(nameof(ActiveWorkoutPhasePaused));
    public static string ActiveWorkoutPhaseComplete => Get(nameof(ActiveWorkoutPhaseComplete));
    public static string ActiveWorkoutPhaseEnded => Get(nameof(ActiveWorkoutPhaseEnded));
    public static string ActiveWorkoutDrillFormat => Get(nameof(ActiveWorkoutDrillFormat));
    public static string ActiveWorkoutPaceFormat => Get(nameof(ActiveWorkoutPaceFormat));
    public static string ActiveWorkoutNoWorkout => Get(nameof(ActiveWorkoutNoWorkout));

    // ═══ Active workout controls and dialogs ═══
    public static string ActiveWorkoutPauseButton => Get(nameof(ActiveWorkoutPauseButton));
    public static string ActiveWorkoutResumeButton => Get(nameof(ActiveWorkoutResumeButton));
    public static string ActiveWorkoutSlowerButton => Get(nameof(ActiveWorkoutSlowerButton));
    public static string ActiveWorkoutFasterButton => Get(nameof(ActiveWorkoutFasterButton));
    public static string ActiveWorkoutSkipRoundButton => Get(nameof(ActiveWorkoutSkipRoundButton));
    public static string ActiveWorkoutSkipRestButton => Get(nameof(ActiveWorkoutSkipRestButton));
    public static string SheetWarmUpSwitch => Get(nameof(SheetWarmUpSwitch));
    public static string SheetCoolDownSwitch => Get(nameof(SheetCoolDownSwitch));
    public static string ActiveWorkoutSkipWarmUpButton => Get(nameof(ActiveWorkoutSkipWarmUpButton));
    public static string ActiveWorkoutSkipCoolDownButton => Get(nameof(ActiveWorkoutSkipCoolDownButton));
    public static string SummaryCalledCombinations => Get(nameof(SummaryCalledCombinations));
    public static string SummaryDrillRepeated => Get(nameof(SummaryDrillRepeated));
    public static string ActiveWorkoutEndButton => Get(nameof(ActiveWorkoutEndButton));
    public static string ActiveWorkoutDoneButton => Get(nameof(ActiveWorkoutDoneButton));
    public static string ActiveWorkoutEndDialogTitle => Get(nameof(ActiveWorkoutEndDialogTitle));
    public static string ActiveWorkoutEndDialogMessage => Get(nameof(ActiveWorkoutEndDialogMessage));
    public static string ActiveWorkoutEndDialogConfirm => Get(nameof(ActiveWorkoutEndDialogConfirm));
    public static string ActiveWorkoutEndDialogCancel => Get(nameof(ActiveWorkoutEndDialogCancel));
    public static string ActiveWorkoutRecoverDialogTitle => Get(nameof(ActiveWorkoutRecoverDialogTitle));
    public static string ActiveWorkoutRecoverDialogMessage => Get(nameof(ActiveWorkoutRecoverDialogMessage));
    public static string ActiveWorkoutRecoverDialogYes => Get(nameof(ActiveWorkoutRecoverDialogYes));
    public static string ActiveWorkoutRecoverDialogNo => Get(nameof(ActiveWorkoutRecoverDialogNo));
    public static string ActiveWorkoutFailed => Get(nameof(ActiveWorkoutFailed));

    // ═══ Post-workout survey ═══
    public static string SurveyTitle => Get(nameof(SurveyTitle));
    public static string SurveyPacingQuestion => Get(nameof(SurveyPacingQuestion));
    public static string SurveyDifficultyQuestion => Get(nameof(SurveyDifficultyQuestion));
    public static string SurveyTooSlow => Get(nameof(SurveyTooSlow));
    public static string SurveyJustRight => Get(nameof(SurveyJustRight));
    public static string SurveyTooFast => Get(nameof(SurveyTooFast));
    public static string SurveyTooSimple => Get(nameof(SurveyTooSimple));
    public static string SurveyTooComplex => Get(nameof(SurveyTooComplex));
    public static string SurveySubmitButton => Get(nameof(SurveySubmitButton));
    public static string SurveyNextHarder => Get(nameof(SurveyNextHarder));
    public static string SurveyNextEasier => Get(nameof(SurveyNextEasier));
    public static string SurveyNextSame => Get(nameof(SurveyNextSame));
    public static string SurveyNextFasterSimpler => Get(nameof(SurveyNextFasterSimpler));
    public static string SurveyNextSlowerComplex => Get(nameof(SurveyNextSlowerComplex));
    public static string SurveyFailed => Get(nameof(SurveyFailed));

    // ═══ Workout summary and Start Workout pop-up (BXT-28) ═══
    public static string TechniqueJab => Get(nameof(TechniqueJab));
    public static string TechniqueJabSouthpaw => Get(nameof(TechniqueJabSouthpaw));
    public static string TechniqueCross => Get(nameof(TechniqueCross));
    public static string TechniqueCrossSouthpaw => Get(nameof(TechniqueCrossSouthpaw));
    public static string TechniqueLeftHook => Get(nameof(TechniqueLeftHook));
    public static string TechniqueRightHook => Get(nameof(TechniqueRightHook));
    public static string TechniqueLeftUppercut => Get(nameof(TechniqueLeftUppercut));
    public static string TechniqueRightUppercut => Get(nameof(TechniqueRightUppercut));
    public static string TechniqueBodyJab => Get(nameof(TechniqueBodyJab));
    public static string TechniqueBodyJabSouthpaw => Get(nameof(TechniqueBodyJabSouthpaw));
    public static string TechniqueBodyCross => Get(nameof(TechniqueBodyCross));
    public static string TechniqueBodyCrossSouthpaw => Get(nameof(TechniqueBodyCrossSouthpaw));
    public static string TechniqueLeftBodyHook => Get(nameof(TechniqueLeftBodyHook));
    public static string TechniqueRightBodyHook => Get(nameof(TechniqueRightBodyHook));
    public static string TechniqueLeftTeep => Get(nameof(TechniqueLeftTeep));
    public static string TechniqueRightTeep => Get(nameof(TechniqueRightTeep));
    public static string TechniqueLeftLowKick => Get(nameof(TechniqueLeftLowKick));
    public static string TechniqueRightLowKick => Get(nameof(TechniqueRightLowKick));
    public static string TechniqueLeftMiddleKick => Get(nameof(TechniqueLeftMiddleKick));
    public static string TechniqueRightMiddleKick => Get(nameof(TechniqueRightMiddleKick));
    public static string TechniqueLeftHighKick => Get(nameof(TechniqueLeftHighKick));
    public static string TechniqueRightHighKick => Get(nameof(TechniqueRightHighKick));
    public static string TechniqueSwitchKick => Get(nameof(TechniqueSwitchKick));
    public static string TechniqueLeftKnee => Get(nameof(TechniqueLeftKnee));
    public static string TechniqueRightKnee => Get(nameof(TechniqueRightKnee));
    public static string TechniqueLeftElbow => Get(nameof(TechniqueLeftElbow));
    public static string TechniqueRightElbow => Get(nameof(TechniqueRightElbow));
    public static string TechniqueDownwardElbow => Get(nameof(TechniqueDownwardElbow));
    public static string TechniqueSlip => Get(nameof(TechniqueSlip));
    public static string TechniqueDuck => Get(nameof(TechniqueDuck));
    public static string TechniqueRoll => Get(nameof(TechniqueRoll));
    public static string TechniqueLeanBack => Get(nameof(TechniqueLeanBack));
    public static string TechniqueParry => Get(nameof(TechniqueParry));
    public static string TechniqueBlockHigh => Get(nameof(TechniqueBlockHigh));
    public static string TechniqueBlockBody => Get(nameof(TechniqueBlockBody));
    public static string TechniqueCheckKick => Get(nameof(TechniqueCheckKick));
    public static string TechniqueLowKickEvade => Get(nameof(TechniqueLowKickEvade));
    public static string TechniqueStepBack => Get(nameof(TechniqueStepBack));
    public static string TechniqueStepForward => Get(nameof(TechniqueStepForward));
    public static string TechniquePivot => Get(nameof(TechniquePivot));
    public static string TechniqueSidestep => Get(nameof(TechniqueSidestep));
    public static string TechniqueSwitchStance => Get(nameof(TechniqueSwitchStance));
    public static string TechniqueSprawl => Get(nameof(TechniqueSprawl));
    public static string TechniquePushup => Get(nameof(TechniquePushup));
    public static string TechniqueSquatJump => Get(nameof(TechniqueSquatJump));
    public static string TechniqueMountainClimber => Get(nameof(TechniqueMountainClimber));
    public static string TechniqueBurpee => Get(nameof(TechniqueBurpee));
    public static string TechniqueLightBounce => Get(nameof(TechniqueLightBounce));
    public static string TechniqueArmCircles => Get(nameof(TechniqueArmCircles));
    public static string TechniqueJumpingJacks => Get(nameof(TechniqueJumpingJacks));
    public static string TechniqueHipCircles => Get(nameof(TechniqueHipCircles));
    public static string TechniqueHighKnees => Get(nameof(TechniqueHighKnees));
    public static string TechniqueTorsoTwists => Get(nameof(TechniqueTorsoTwists));
    public static string TechniqueBodyweightSquats => Get(nameof(TechniqueBodyweightSquats));
    public static string TechniqueMarchHighKnees => Get(nameof(TechniqueMarchHighKnees));
    public static string TechniqueArmSwings => Get(nameof(TechniqueArmSwings));
    public static string TechniqueWristCircles => Get(nameof(TechniqueWristCircles));
    public static string TechniqueKneeCircles => Get(nameof(TechniqueKneeCircles));
    public static string TechniqueSideBends => Get(nameof(TechniqueSideBends));
    public static string TechniqueForwardLunges => Get(nameof(TechniqueForwardLunges));
    public static string TechniqueSideLunges => Get(nameof(TechniqueSideLunges));
    public static string TechniqueInchworms => Get(nameof(TechniqueInchworms));
    public static string TechniqueButtKicks => Get(nameof(TechniqueButtKicks));
    public static string TechniqueSideShuffles => Get(nameof(TechniqueSideShuffles));
    public static string TechniqueImaginaryJumpRope => Get(nameof(TechniqueImaginaryJumpRope));
    public static string TechniqueNeckRolls => Get(nameof(TechniqueNeckRolls));
    public static string TechniqueShoulderRolls => Get(nameof(TechniqueShoulderRolls));
    public static string TechniqueChestStretch => Get(nameof(TechniqueChestStretch));
    public static string TechniqueUpperBackStretch => Get(nameof(TechniqueUpperBackStretch));
    public static string TechniqueStandingForwardFold => Get(nameof(TechniqueStandingForwardFold));
    public static string TechniqueWideLegFold => Get(nameof(TechniqueWideLegFold));
    public static string TechniquePlank => Get(nameof(TechniquePlank));
    public static string TechniqueCatCow => Get(nameof(TechniqueCatCow));
    public static string TechniqueCobraStretch => Get(nameof(TechniqueCobraStretch));
    public static string TechniqueChildsPose => Get(nameof(TechniqueChildsPose));
    public static string TechniqueButterflyStretch => Get(nameof(TechniqueButterflyStretch));
    public static string TechniqueKneesToChest => Get(nameof(TechniqueKneesToChest));
    public static string TechniqueDeepBreathing => Get(nameof(TechniqueDeepBreathing));
    public static string GoalExplainTechnique => Get(nameof(GoalExplainTechnique));
    public static string GoalExplainCoordination => Get(nameof(GoalExplainCoordination));
    public static string GoalExplainSpeed => Get(nameof(GoalExplainSpeed));
    public static string GoalExplainPower => Get(nameof(GoalExplainPower));
    public static string GoalExplainAerobic => Get(nameof(GoalExplainAerobic));
    public static string GoalExplainHighIntensity => Get(nameof(GoalExplainHighIntensity));
    public static string GoalExplainFight => Get(nameof(GoalExplainFight));
    public static string GoalExplainMixed => Get(nameof(GoalExplainMixed));
    public static string SummaryTitle => Get(nameof(SummaryTitle));
    public static string SummaryGoalFormat => Get(nameof(SummaryGoalFormat));
    public static string SummaryRoundFormat => Get(nameof(SummaryRoundFormat));
    public static string SummaryFocusFormat => Get(nameof(SummaryFocusFormat));
    public static string SummaryRestFormat => Get(nameof(SummaryRestFormat));
    public static string SummaryIntervalsFormat => Get(nameof(SummaryIntervalsFormat));
    public static string SummarySeconds => Get(nameof(SummarySeconds));
    public static string SummaryDrillIndividual => Get(nameof(SummaryDrillIndividual));
    public static string SummaryDrillContinuous => Get(nameof(SummaryDrillContinuous));
    public static string SummaryDrillCoachPaced => Get(nameof(SummaryDrillCoachPaced));
    public static string SummaryDrillSelfPaced => Get(nameof(SummaryDrillSelfPaced));
    public static string SummaryDrillConditioning => Get(nameof(SummaryDrillConditioning));
    public static string SummaryFinisher => Get(nameof(SummaryFinisher));
    public static string SheetSummaryButton => Get(nameof(SheetSummaryButton));
    public static string HomeCreateCustomButton => Get(nameof(HomeCreateCustomButton));
}
