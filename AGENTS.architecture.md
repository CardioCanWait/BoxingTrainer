# AGENTS.architecture.md

> GENERATED FILE: produced by CardioCanWait.ArchiTools.AgentsGen from rule descriptors.
> Manual edits will be overwritten.

This document describes architecture rules enforced for `Ccw.Boxing.BoxingTrainer`.
It is generated from rule descriptors in the CardioCanWait.ArchiTools rule code.

## How to use
- Treat this as the authoritative rule catalog for architecture test outcomes.
- Read the intent and rationale before adding suppressions.
- Apply fixes in code structure first; suppress only with explicit, temporary justification.

## Rule Catalog

### CQS

#### CCW301_CommandsAndQueriesMustLiveInApplication - Commands and Queries must be Application records under feature slices
- Intent: Command/Query contracts should be immutable record types owned by Application feature namespaces.
- Why this matters: Record-based use-case contracts keep orchestration explicit and deterministic for generated code.
- How to comply: Define *Command/*Query as records in Application.Features.<Feature>.Commands|Queries namespaces only.

#### CCW302_CommandTypesMustHaveExactlyOneServiceHandle - Command types must have exactly one service Handle overload
- Intent: Every command should map to one, and only one, Service.Handle overload.
- Why this matters: Single ownership per command avoids ambiguous write-side behavior.
- How to comply: For each *Command type, keep exactly one public Handle(*Command, ...) overload on one *Service class.

#### CCW303_QueryTypesMustHaveExactlyOneServiceHandle - Query types must have exactly one service Handle overload
- Intent: Every query should map to one, and only one, Service.Handle overload.
- Why this matters: Single ownership per query avoids ambiguous read-side behavior.
- How to comply: For each *Query type, keep exactly one public Handle(*Query, ...) overload on one *Service class.

#### CCW304_ServicesMustExposeOnlyHandleMethods - Services must expose only Handle(Command/Query) public methods
- Intent: Application services should expose a strict use-case API surface.
- Why this matters: Restricting service public API prevents ad-hoc helper/service-locator style drift.
- How to comply: Keep service public methods to Handle(*Command|*Query, ...) only, plus tiny allowlisted lifecycle methods when required.

#### CCW305_TechMayCallOnlyApplicationServicesAndPorts - Tech may call only Application service/contracts and Ports contracts
- Intent: Tech should enter use-cases through service contracts, not arbitrary Application internals.
- Why this matters: A narrow service-based entry point keeps UI orchestration consistent and limits side channels.
- How to comply: Inject *Service plus Command/Query contracts from Application; remove direct dependencies on handlers/helpers from Tech.

#### CCW306_ServicesMustDependOnlyOnPortsDomainPrimitives - Services must depend only on Ports/Domain/Primitives
- Intent: Application services must not depend on Tech or Adapters.
- Why this matters: Use-case services should stay independent from UI/infrastructure implementations.
- How to comply: Inject ports/contracts into services and move tech/adapter concerns out of Application.

#### CCW307_NoGodServicesInApplication - No God services in Application
- Intent: Application services should stay small and focused.
- Why this matters: Large service classes with many public methods are a common architecture smell.
- How to comply: Split oversized *Service classes into focused handlers/use-cases.

#### CCW308_ApplicationServicesMustBeUIAgnostic - Application services must be UI-agnostic
- Intent: Service classes should not depend on MAUI/WPF/UI framework types.
- Why this matters: UI-coupled services blur boundaries and make use-cases non-reusable.
- How to comply: Remove UI framework references from *Service classes and keep UI interaction inside heads/adapters.

#### CCW309_ServicesMustNotContainMapperFormatterCalculatorTypes - Services must not contain mapper/formatter/calculator types
- Intent: Application services should orchestrate use-cases and delegate deterministic transformations to Pure modules.
- Why this matters: Transformation helpers around services create multiple valid homes for logic and increase drift.
- How to comply: Move mapper/formatter/calculator/converter logic to Primitives Pure* modules and call them from services.

#### CCW310_ApplicationMustNotUseReflectionApis - Application must not use reflection APIs
- Intent: Application logic should remain explicit and analyzable without dynamic member access via reflection, activation or type loading by name (Type.GetType("...")). Reading type identity (GetType().Name, typeof, nameof) is allowed.
- Why this matters: Dynamic member access via reflection (enumerating members, getting/setting values, invoking members, reflection-based activation, type loading by name such as Type.GetType("...")) adds hidden behavior paths and weakens deterministic architecture constraints. Reading type identity such as GetType().Name, typeof(T).FullName or nameof is allowed.
- How to comply: Replace reflection-based member access/branching/activation/type loading by name (Type.GetType("...")) with explicit handlers, contracts, and compile-time type flows. Reading type identity (GetType().Name, typeof, nameof) needs no change.

#### CCW910_ServiceInterfacesShouldBeAvoidedByDefault - Service interfaces should be avoided by default
- Intent: Prefer concrete *Service classes unless a specific seam is justified.
- Why this matters: Unnecessary I*Service abstractions add indirection without improving boundary clarity.
- How to comply: Use concrete services by default. If an interface is required, keep it in Application.Features.<Feature>.Services and do not place I*Service in Ports.

### Discovery

#### CCW002_AppKeyMustBeDeterministicallyDiscoverable - DomainKey/AppKey must be deterministically discoverable
- Intent: Discovery must produce one stable selected DomainKey/AppKey with diagnostics.
- Why this matters: Ambiguous discovery leads to non-deterministic rule outcomes.
- How to comply: Ensure app assemblies are consistently named and references make selection deterministic.

#### CCW003_AppKeySelectionMustBeStableForAnchor - DomainKey/AppKey selection must be stable for a given anchor assembly
- Intent: Repeated discovery for the same anchor should select the same app.
- Why this matters: Unstable selection makes architecture tests flaky.
- How to comply: Remove ambiguous app candidates and ensure deterministic naming/reference graph.

#### CCW004_AllPrimaryProjectsMustShareSelectedAppKey - All primary projects must share the selected DomainKey/AppKey
- Intent: Each primary assembly should belong to the same discovered app.
- Why this matters: Mixed app identities break dependency checks and produce false diagnostics.
- How to comply: Rename projects so all primary assemblies use Ccw.<DomainKey>.<AppKey>.<Suffix> with the same identity.

#### CCW005_AppAssembliesMustIncludeAllAssembliesUnderPrefix - AppAssemblies must include all loaded assemblies under app prefix
- Intent: Discovery should expose the full loaded app assembly set for the selected DomainKey/AppKey.
- Why this matters: Missing app assemblies causes rules to silently skip checks.
- How to comply: Ensure app assemblies are loadable and discovery includes all Ccw.<DomainKey>.<AppKey>.* assemblies.

#### CCW011_RequiredPrimaryProjectsMustExist - Required primary projects must exist
- Intent: A selected app must have Domain, Ports, Application, and CompositionRoot projects.
- Why this matters: Core architecture checks rely on these primary layers.
- How to comply: Add missing projects named Ccw.<DomainKey>.<AppKey>.Domain/Ports/Application/CompositionRoot and ensure they are discoverable.

#### CCW012_OptionalPrimaryProjectsMustHaveCorrectNames - Optional primary projects must have correct names
- Intent: If optional primary projects are present, their assembly names must follow naming conventions.
- Why this matters: Consistent naming keeps discovery deterministic and rules readable.
- How to comply: Use suffixes '.Primitives' and '.Adapters.Driven' exactly for optional primary projects.

#### CCW013_TechProjectSuffixMustBeAllowed - Tech project suffix must be allowed
- Intent: Tech project must use one of the supported suffixes.
- Why this matters: Known tech suffixes are part of deterministic app discovery.
- How to comply: Rename tech project to end with one of: .Maui, .Maui.Android, .Maui.iOS, .Maui.Windows, .Wpf, .Web.

#### CCW014_PrimaryProjectAssemblyNamesMustMatchProjectNames - Primary project assembly names must match project names
- Intent: Assembly names should be consistent with csproj names for traceability.
- Why this matters: Mismatches make diagnostics and suppression targets harder to reason about.
- How to comply: Align <AssemblyName> with canonical project naming. Keep the exact required CompositionRoot and use only CompositionRoot.Android, CompositionRoot.iOS or CompositionRoot.Windows for optional platform wiring.

#### CCW015_TemplateOnlyDeleteMeFilesMustNotExist - Template-only files must be removed from app projects
- Intent: Template placeholders should not remain in production app code.
- Why this matters: Template-only artifacts hide unfinished architecture decisions and make generated scaffolding leak into maintained code.
- How to comply: Replace/remove files prefixed with TemplateOnly_DeleteMe_ in app projects once real implementation is added.

#### CCW016_ProjectsMustBeIncludedInSolutionOrExplicitlyExcluded - Projects must be included in a solution or explicitly excluded with a reason
- Intent: Every repository project should either participate in solution-level workflows or be intentionally excluded with documented rationale.
- Why this matters: Projects that exist outside all solutions are easy to miss in builds, test runs, IDE workflows, and maintenance.
- How to comply: Add each *.csproj to a repository solution, or list it in SolutionProjectExclusions.json with a non-empty reason.

### FeatureSlicing

#### CCW201_ApplicationFeatureCodeMustLiveUnderFeatures - Application feature code must live under Application.Features.<Feature>
- Intent: Application types should be organized by feature slices.
- Why this matters: Feature-first layout keeps use-cases cohesive and easier to evolve independently.
- How to comply: Move Application types into namespace path Application.Features.<Feature>.*

#### CCW202_TechFeatureCodeMustLiveUnderFeatures - Tech feature code must live under <Tech>.Features.<Feature>
- Intent: Tech types should also be sliced by feature.
- Why this matters: Consistent feature slicing across Application and Tech limits cross-cutting drift.
- How to comply: Move Tech types into namespace path <Tech>.Features.<Feature>.*. MAUI/WPF UI orchestration services may live under <Tech>.UiServices.*.

#### CCW203_NoCrossFeatureTypeReferencesInsideTech - No cross-feature type references inside Tech
- Intent: A Tech feature should not directly depend on another Tech feature.
- Why this matters: Cross-feature coupling inside UI layer weakens isolation and increases ripple effects.
- How to comply: Move shared contracts to Ports/Primitives or introduce feature-local orchestration.

#### CCW204_UseCasesMustBeFeatureLocal - Use cases must be feature-local by default
- Intent: Global UseCases folders are disallowed unless explicitly suppressed.
- Why this matters: Global use-case buckets hide feature boundaries and encourage accidental coupling.
- How to comply: Move use-case types under Application.Features.<Feature>.UseCases.*

#### CCW205_FeatureNamespaceSegmentMustBeValid - Feature folder name must match root namespace segment
- Intent: The feature segment after .Features. must be a real feature name.
- Why this matters: Invalid namespace segments usually indicate folder/namespace drift.
- How to comply: Ensure namespace path uses <Root>.Features.<Feature>.<SubFolder> and not generic buckets.

### Layering

#### CCW101_DomainMustNotReferenceOtherAppProjects - Domain must not reference Ports/Application/Adapters/Tech
- Intent: Domain should remain independent from outer layers.
- Why this matters: Keeps domain logic portable and framework-agnostic.
- How to comply: Remove forbidden references from Domain and move integration concerns outward.

#### CCW102_PrimitivesMustNotReferenceOutwardLayers - Primitives must not reference Ports/Application/Adapters/CompositionRoot/Tech
- Intent: Primitives should remain a dependency-minimal shared kernel.
- Why this matters: Outward dependencies in primitives create wide coupling.
- How to comply: Move behavior that depends on higher layers out of Primitives.

#### CCW103_PortsMustNotReferenceOutwardLayers - Ports must not reference Application/Adapters/CompositionRoot/Tech
- Intent: Ports should define boundaries, not depend on outer implementation layers.
- Why this matters: Maintains clean dependency flow and stable contracts.
- How to comply: Remove outward references from Ports and keep only contracts.

#### CCW104_ApplicationMustNotReferenceAdaptersOrTech - Application must not reference Adapters/CompositionRoot/Tech
- Intent: Use cases should depend on domain/contracts, not framework implementations.
- Why this matters: Prevents infrastructure and UI details from leaking into application layer.
- How to comply: Depend on ports and pure domain abstractions instead of adapters or UI projects.

#### CCW105_AdaptersDrivenMustNotReferenceApplicationOrTech - Adapters.Driven must not reference Application/CompositionRoot/Tech
- Intent: Driven adapters and native Maui.Android/iOS/Windows adapters should not depend on Application, composition wiring or SDK head layers.
- Why this matters: Keeps adapters replaceable and avoids circular architecture pressure.
- How to comply: Use ports + domain types in driven adapters and keep application/UI wiring outside.

#### CCW106_TechMustNotReferenceAdaptersDriven - Tech project must not reference Adapters.Driven
- Intent: UI/driving adapter should not depend on driven adapters directly; it should depend on Application (use cases) and Ports.
- Why this matters: Prevents leaking infrastructure details into UI and keeps replacement of adapters easy.
- How to comply: Remove references from *.Maui/Wpf/Web to *.Adapters.Driven. Depend on Application + Ports; adapters are wired in <App>.CompositionRoot.

#### CCW107_DependencyDirectionMustBeInwardOnly - Dependency direction must be inward-only
- Intent: Outer layers may depend inward, but inner layers must never depend outward. Native Maui platform assemblies have adapter rank and must not reference composition wiring or heads.
- Why this matters: Global inward-only dependency rule catches boundary leaks not covered by single-edge rules.
- How to comply: Reverse dependency direction using ports/abstractions so references point inward.

#### CCW108_CoreLayersMustNotReferenceMicrosoftExtensions - Core layers must not reference Microsoft.Extensions.*
- Intent: Domain/Primitives/Ports/Application must stay free from DI/config/logging framework coupling.
- Why this matters: Core logic should remain framework-agnostic and testable.
- How to comply: Move Microsoft.Extensions dependencies to outer layers (adapters/composition root).

#### CCW109_NoIoApisOutsideAdaptersDriven - No IO APIs outside Adapters.Driven/platform adapters
- Intent: Direct IO should be isolated behind adapters and platform implementations. CompositionRoot is exempt as it is the wiring layer responsible for instantiating concrete types with platform-specific constructor arguments.
- Why this matters: IO calls in UI/core layers bypass ports/adapters and create architecture side channels.
- How to comply: Move HttpClient/File/SQLite/device storage/platform API usage to Adapters.Driven or platform adapters and expose behavior through Ports. CompositionRoot may use platform APIs solely to pass configuration arguments (e.g. file paths) to adapter constructors.

#### CCW110_PreprocessorDirectivesMustBeWhitelisted - Preprocessor directives must use whitelisted store/ads symbols outside CompositionRoot and Foundation
- Intent: Keep conditional compilation narrow and policy-driven, while allowing composition wiring and Foundation infrastructure to vary by build context.
- Why this matters: Arbitrary preprocessor branches hide side channels and make behaviour hard to reason about. CompositionRoot and Foundation are the only allowed exceptions: CompositionRoot wires implementations per build variant; Foundation owns cross-cutting infrastructure that may gate debug/release behaviour.
- How to comply: Outside CompositionRoot and Foundation, remove directives or restrict #if/#elif expressions to CCW_STORE_* and CCW_ADS_* symbols.

#### CCW115_CsprojConditionalCompilationMustBeWhitelisted - Csproj conditional compilation must be whitelisted
- Intent: Project-level condition logic should be constrained to approved build dimensions.
- Why this matters: Arbitrary csproj conditions create hidden variants and increase architectural drift.
- How to comply: Remove custom Condition attributes or limit them to approved CcwStoreFlavor/CcwAdsMode expressions.

#### CCW116_CompositionRootMustNotDefineImplementationTypes - CompositionRoot must not define implementation types
- Intent: Shared and Android/iOS/Windows CompositionRoot projects should only wire dependencies and must declare only static wiring classes, not runtime implementations or contracts.
- Why this matters: Concrete runtime implementations in CompositionRoot blur composition and infrastructure responsibilities.
- How to comply: Move concrete classes from CompositionRoot to Adapters/Platform projects and keep only static wiring entry points in shared and platform CompositionRoot projects.

#### CCW216_HeadProjectsMustNotReferenceOtherHeads - Head projects must not reference each other
- Intent: Keep each head (Maui/Web/Wpf/...) independent for packaging and platform-specific evolution.
- Why this matters: When one head depends on another, platform boundaries blur and adding/removing a head becomes risky.
- How to comply: Extract shared code into core layers or Ccw.<DomainKey>.Shared.* and remove direct head-to-head references.

### Localization

#### CCW_L10N_001_UiMustNotContainHardcodedUserFacingStrings - UI must not contain hardcoded user-facing strings
- Intent: MAUI UI text should flow through AppResources RESX files instead of inline literals.
- Why this matters: Hardcoded UI strings block multilingual-by-design workflows and increase translation drift.
- How to comply: Move UI literals into Resources/Strings/AppResources.resx and reference keys via x:Static/StaticResource/localization bindings.

#### CCW_L10N_002_MauiHeadMustContainBaseAppResourcesResx - MAUI head must contain base AppResources.resx
- Intent: Every MAUI head should define canonical UI resources in Resources/Strings/AppResources.resx.
- Why this matters: A stable base resource file is required for deterministic translation workflows.
- How to comply: Add Resources/Strings/AppResources.resx in the MAUI project and move default (English) strings there.

#### CCW_L10N_003_LocalizedResxFilesMustExistAndContainAllBaseKeys - Localized RESX files must exist and contain all base keys
- Intent: Declared supported cultures must have AppResources.<culture>.resx files with complete key coverage.
- Why this matters: Missing language files or keys produce partial and inconsistent UX.
- How to comply: Define cultures in Resources/Strings/supported-cultures.txt and add AppResources.<culture>.resx with all keys from AppResources.resx.

#### CCW_L10N_004_LocalizedResxValuesMustPreservePlaceholderParity - Localized RESX values must preserve placeholder parity
- Intent: Placeholders (for example {0}, {1}) in translations must match the base resource value.
- Why this matters: Placeholder mismatches break runtime formatting or display corrupted text.
- How to comply: Keep placeholder tokens identical between AppResources.resx and AppResources.<culture>.resx values for each key.

#### CCW_L10N_005_AmbiguousResxKeysMustIncludeTranslatorComment - Ambiguous RESX keys must include translator comments
- Intent: Short or ambiguous strings should carry translator context in <comment>.
- Why this matters: LLM/human translators need context to choose the correct wording and grammar.
- How to comply: Add a <comment> for ambiguous entries in AppResources.resx describing where/how the string is used.

#### CCW_L10N_006_AllResxUiStringsMustIncludeNonEmptyComment - All RESX UI strings must include a non-empty comment
- Intent: Every entry in AppResources.resx (the base file) should include translator context in <comment>.
- Why this matters: Consistent translator context in the base resource file enables reliable human/LLM translation quality and reduces ambiguity. Localized files (AppResources.<culture>.resx) are translation output and do not require comments.
- How to comply: For each <data name=...> entry in AppResources.resx, add a meaningful non-empty <comment> describing usage/context.

#### CCW_L10N_007_AndroidPlatformStringsMustBeLocalized - Android platform strings must be localized for each declared culture
- Intent: If an Android project contains Resources/values/strings.xml, equivalent locale-specific variants must exist for every culture declared in supported-cultures.txt.
- Why this matters: The Android app name and other platform-level strings visible in the Google Play Store and on the device home screen come from values/strings.xml. Without per-locale variants the display name stays in the default language for all users, breaking store listing quality and platform accessibility standards.
- How to comply: For each culture in supported-cultures.txt add Android Resources/values-{locale}/strings.xml with all translatable base keys. Use language/region qualifiers (values-es, values-es-rMX) or BCP 47 qualifiers for scripts, numeric regions and variants (values-b+zh+Hans, values-b+es+419). Android's fil/tl language equivalents are accepted without changing the requested script or region.

#### CCW_L10N_008_IosPlatformInfoPlistStringsMustBeLocalized - iOS platform InfoPlist strings must be localized for each declared culture
- Intent: If Platforms/iOS/Base.lproj/InfoPlist.strings exists, locale-specific variants must exist for every culture declared in supported-cultures.txt.
- Why this matters: The iOS app display name and other Info.plist keys visible in the Apple App Store and on the device home screen come from InfoPlist.strings. Without per-locale .lproj variants the display name stays in the default language for all users, failing Apple App Store localization requirements and reducing discoverability.
- How to comply: For each culture in supported-cultures.txt add Platforms/iOS/{culture}.lproj/InfoPlist.strings (e.g. Platforms/iOS/es.lproj/InfoPlist.strings) containing at minimum the CFBundleDisplayName key.

#### CCW_L10N_009_AndroidWidgetLayoutsMustNotContainHardcodedUserFacingStrings - Android widget layouts must not contain hardcoded user-facing strings
- Intent: Android widget and platform resource XML should reference localized string resources instead of inline literals.
- Why this matters: Inline literals in Android resource XML bypass platform localization and leave widgets partially untranslated.
- How to comply: Move user-facing Android XML literals into Platforms/Android/Resources/values/strings.xml and reference them via @string/... in widget/resource XML.

#### CCW_L10N_010_AndroidWidgetCodeMustNotContainHardcodedUserFacingStrings - Android widget code must not contain hardcoded user-facing strings
- Intent: Android widget update code should resolve localized resources instead of writing inline literals into RemoteViews.
- Why this matters: Inline widget literals in platform code bypass Android resource localization and create untranslated widget surfaces.
- How to comply: Replace hardcoded literals passed to widget UI APIs such as SetTextViewText or SetContentDescription with Android string resource lookups.

#### CCW_L10N_011_AndroidStringReferencesMustExistInBaseValues - Android string references must exist in base values strings
- Intent: Android resource XML should only reference @string keys that exist in the base values/strings.xml file.
- Why this matters: Dangling Android string references fail at build time or produce broken widget metadata and layouts.
- How to comply: Define each referenced @string/... key in Platforms/Android/Resources/values/strings.xml before using it from Android resource XML.

#### CCW_L10N_012_AllAndroidStringEntriesMustIncludeNonEmptyComment - All Android string entries must include non-empty translator comments
- Intent: Every Android strings.xml entry should carry translator context, not just ambiguous ones.
- Why this matters: Consistent context reduces translation drift and avoids incorrect handling of labels, placeholders, brand names, and invariant identifiers.
- How to comply: Add an XML comment immediately above each <string> entry in every Android strings.xml file explaining where it appears and what parts must stay unchanged.

### Maui

#### CCW401_ViewModelsMustNotReferenceAdaptersDriven - ViewModels must not reference Adapters.Driven or platform implementation assemblies
- Intent: UI ViewModels should not depend directly on driven adapters or platform implementations.
- Why this matters: Prevents infrastructure coupling in UI and keeps MVVM boundaries clean.
- How to comply: Use Application services and approved ports in ViewModels, not concrete adapter/platform implementation types.

#### CCW402_ViewModelsMustNotUseServiceLocator - ViewModels must not use IServiceProvider/service locator
- Intent: ViewModels should have explicit dependencies instead of a service-locator anti-pattern.
- Why this matters: Service locator hides coupling and makes object graphs hard to reason about.
- How to comply: Inject concrete handler/port dependencies directly, not IServiceProvider.

#### CCW403_ViewModelsMustNotInstantiateNonUiServices - ViewModels must not instantiate non-UI services
- Intent: ViewModels should receive dependencies via injection, not create service objects directly.
- Why this matters: Direct construction in ViewModels hides dependencies and makes testing harder.
- How to comply: Inject dependencies via constructor parameters; avoid `new` for concrete *Service/*Repository/*Adapter/*Mapper/*Calculator/*Converter types inside ViewModels.

#### CCW404_ViewModelsMustNotContainMappingCalculationConversionLogic - ViewModels must not contain mapping/calculation/conversion logic
- Intent: Mapping and calculations should live outside ViewModels.
- Why this matters: Keeps ViewModels thin and focused on state + command orchestration.
- How to comply: Move deterministic mapper/calculator/converter logic to Pure* modules in Primitives and call those modules from services.

#### CCW405_ViewModelsConstructorDependenciesMustBeWhitelisted - ViewModel constructor dependencies must stay app-facing and avoid forbidden boundary types
- Intent: ViewModels should depend on app-facing collaborators, not service locators or infrastructure boundary types that move application orchestration into the MAUI head.
- Why this matters: When ViewModels inject adapters, handler types, or many direct ports, screen code starts orchestrating IO and business flow itself instead of delegating to app-facing collaborators. That makes use cases harder to reuse, spreads orchestration across screens, and hides architecture boundaries behind convenient constructor wiring.
- How to comply: Keep ViewModel dependencies app-facing. Application *Service types remain a good default, but other app-facing collaborators such as coordinators or facades are acceptable too. Inject ILogger<T>, ISettingsPort, ISettings, INavigationPort, CancellationToken, INavigation, or INavigationService only when the dependency is genuinely screen-local. Route wider IO and business workflows through Application services or MAUI-local UiServices instead of injecting handlers, IServiceProvider, adapters, CompositionRoot/platform types, or arbitrary I*Port contracts into the ViewModel.

#### CCW406_ViewModelsMustExposeMinimalPublicSurface - ViewModels must expose minimal public surface
- Intent: ViewModels should avoid extra public helper methods.
- Why this matters: Public helper APIs in ViewModels are a sign that logic is leaking out of Application.
- How to comply: Keep public API to bindable properties and command members; make helper methods private/internal elsewhere.

#### CCW601_ViewModelsMustInheritObservableObject - ViewModels must inherit ObservableObject
- Intent: MAUI MVVM ViewModels must use CommunityToolkit.Mvvm observable base type.
- Why this matters: Ensures consistent property change behavior and toolkit conventions.
- How to comply: Inherit from CommunityToolkit.Mvvm.ComponentModel.ObservableObject.

#### CCW602_BindablePropertiesMustUseObservableProperty - Bindable ViewModel properties must use [ObservableProperty]
- Intent: State exposed for binding should use toolkit-generated observable properties.
- Why this matters: Using [ObservableProperty] keeps change notifications consistent and reduces boilerplate bugs.
- How to comply: Replace explicit public settable properties with private fields annotated by [ObservableProperty].

#### CCW603_CommandsMustUseRelayCommand - Commands must use [RelayCommand]
- Intent: ViewModel command methods should use CommunityToolkit relay-command generation.
- Why this matters: Standardizes command wiring and reduces hand-written command boilerplate.
- How to comply: Annotate command methods with [RelayCommand].

#### CCW604_NoMicrosoftMauiInCore - Core projects must not reference Microsoft.Maui.*
- Intent: Keep core tech-agnostic; UI tech stays in the .Maui project.
- Why this matters: Prevents MAUI types from leaking into Domain/Ports/Application.
- How to comply: Move MAUI-dependent code into the .Maui project or behind ports implemented in Adapters.Driven.

#### CCW605_TechProjectMustBeMaui - Maui head project must be exactly .Maui
- Intent: For MAUI rule pack usage, selected app must expose a MAUI head project with canonical naming.
- Why this matters: Prevents applying MAUI-specific rules to non-MAUI tech assemblies.
- How to comply: Ensure Maui head assembly is named Ccw.<DomainKey>.<AppKey>.Maui.

#### CCW611_NoShellCurrentUsageInViewModels - No direct Shell.Current usage inside ViewModels
- Intent: ViewModels should not navigate via Shell.Current directly.
- Why this matters: Direct Shell usage couples ViewModels to UI framework navigation details.
- How to comply: Move navigation to app services/handlers and inject abstractions into ViewModels.

#### CCW612_NoMauiTypesInCoreLayers - No MAUI controls/types in Domain/Ports/Application
- Intent: Core layers must remain independent from MAUI UI types.
- Why this matters: UI framework type usage in core layers breaks architecture boundaries and portability.
- How to comply: Remove Microsoft.Maui.* type usage from Domain/Primitives/Ports/Application.

#### CCW643_MauiUiOrchestrationServicesMustLiveInUiServicesNamespaceAndStayIsolated - MAUI UI orchestration services must live in UiServices namespace and stay isolated
- Intent: Navigation/routing/ad-gate orchestration belongs to MAUI-local UiServices, not ports/adapters.
- Why this matters: A canonical UiServices zone keeps UI orchestration explicit while avoiding infrastructure coupling and fake edge abstractions.
- How to comply: Place UI orchestration services under <App>.Maui.UiServices.* and keep them independent from Adapters.Driven and platform implementation assemblies.

### MauiAds

#### CCW634_MauiProjectMustDefineAdsModeBuildConstants - Maui project must define ads mode build constants
- Intent: Ad-enabled and ad-free packages should be produced from one codebase with explicit build mode.
- Why this matters: Explicit ads mode conventions avoid accidental ad SDK coupling and keep no-ads packages clean.
- How to comply: In <App>.Maui.csproj define CcwAdsMode (default Disabled) and DefineConstants for CCW_ADS_DISABLED (Disabled), CCW_ADS_ADMOB (AdMob), and CCW_ADS_HUAWEI (Huawei).

#### CCW635_AdsSdkDependenciesMustBeIsolated - Ads SDK dependencies must be isolated in dedicated ads projects
- Intent: Ads SDK usage should stay in engine-specific ads implementation projects.
- Why this matters: Isolating ad SDKs prevents ad-free and non-target-store variants from carrying unnecessary dependencies.
- How to comply: Move ads SDK dependent code to <App>.Maui.Ads.AdMob(.Android) or <App>.Maui.Ads.Huawei projects and keep core MAUI/UI code SDK-agnostic.

#### CCW636_AdsProviderTypesMustImplementAdsContracts - Ads implementation projects must implement Ads.Core interfaces
- Intent: Each ads implementation project should expose at least one provider implementing ads contracts.
- Why this matters: Dedicated ads-contract implementations make ads engines swappable while preserving shared UI and business code.
- How to comply: In each <App>.Maui.Ads.* implementation project, implement at least one interface declared in <App>.Maui.Ads.Core.

#### CCW637_NoAdsProviderMustExist - Ads.Core must provide a no-op ads implementation
- Intent: Ad-free package variants require a deterministic no-op implementation in Ads.Core.
- Why this matters: Keeping the no-op implementation inside Ads.Core avoids extra project sprawl while preserving deterministic ad-free behavior.
- How to comply: Add a concrete NoOp ads service in <App>.Maui.Ads.Core that implements an ads interface from the same project.

#### CCW638_AdsImplementationProjectsMustExist - Dedicated ads implementation projects must exist
- Intent: Ads contracts/no-op and engine-specific ads implementations must be represented by dedicated projects.
- Why this matters: Dedicated projects keep ad SDK dependencies isolated while keeping the no-op implementation in a lightweight core project.
- How to comply: Add projects: <App>.Maui.Ads.Core, <App>.Maui.Ads.AdMob(.Android), <App>.Maui.Ads.Huawei.

#### CCW639_MauiProjectMustReferenceAdsImplementationsConditionally - Maui project must reference ads implementations conditionally
- Intent: MAUI project should include only one ads implementation per package variant via MSBuild conditions.
- Why this matters: Conditional dependency references prevent ad-free variants from carrying ads SDK dependencies.
- How to comply: In <App>.Maui.csproj, <App>.CompositionRoot(.Android/.iOS/.Windows).csproj, or <App>.Foundation.csproj add either ProjectReference or PackageReference entries for the ads-core dependency and conditional AdMob(.Android)/Huawei references based on CcwAdsMode and CcwStoreFlavor.

#### CCW640_AdsProjectsMustLiveUnderSrcAdsFolder - Ads projects must live under src/Ads or src/Foundation/Ads
- Intent: Ads-related projects should be grouped consistently under a dedicated ads folder.
- Why this matters: Keeping ads projects under a dedicated folder improves discoverability and avoids sprawl. Both src/Ads (classic layout) and src/Foundation/Ads (Foundation layout) are accepted.
- How to comply: Place <App>.Maui.Ads.* projects under src/Ads or src/Foundation/Ads and keep solution-folder grouping aligned.

### MauiCodeLayout

#### CCW625_CSharpFileNameMustMatchTopLevelClass - C# file name must match its single top-level class name
- Intent: Files with exactly one top-level class should be named after that class.
- Why this matters: File/class name alignment improves navigation and lowers maintenance friction.
- How to comply: Rename the file to <ClassName>.cs or rename the class so file and class names match.

#### CCW626_CSharpNamespaceMustMatchFolder - C# namespace must match folder path under MAUI project root
- Intent: Top-level classes should use namespace aligned with root namespace and folder location.
- Why this matters: Namespace/folder drift makes architecture harder to understand and maintain.
- How to comply: Set namespace to <RootNamespace>.<FolderPath> for each C# file in MAUI project.

#### CCW627_CSharpFilesMustContainAtMostOneTopLevelClass - C# files should contain at most one top-level class
- Intent: Keep one primary class per file to reduce accidental coupling and improve discoverability.
- Why this matters: One-class-per-file makes ownership and changes more predictable.
- How to comply: Split files so each top-level class is declared in its own .cs file.

### MauiPlatform

#### CCW641_MauiPlatformApisMustBeIsolatedToMauiPlatformAssemblies - MAUI platform APIs must be isolated to Maui platform assemblies
- Intent: Platform API usage must stay in <App>.Maui.Android/<App>.Maui.iOS/<App>.Maui.Windows.
- Why this matters: Keeping platform APIs out of UI/core layers prevents side-channel coupling and keeps Ports as the only platform capability boundary.
- How to comply: Move platform API usage to <App>.Maui.<Platform> adapter projects and expose capabilities via Ports interfaces wired in CompositionRoot.

#### CCW642_MauiPlatformAssembliesMayOnlyBeReferencedByCompositionRoot - Maui platform assemblies may only be referenced by CompositionRoot
- Intent: Native adapters may be referenced only by shared CompositionRoot or the matching Android/iOS/Windows composition root. MAUI head bootstrap may call platform composition entry points.
- Why this matters: Bounded platform wiring keeps native implementation dependencies out of UI/core layers while allowing SDK-specific bootstrap without moving native IO into composition.
- How to comply: Reference native concrete implementations only in shared CompositionRoot or matching CompositionRoot.Android/iOS/Windows. MAUI head bootstrap calls static platform composition entry points; native adapters and core layers must not call composition roots. Elsewhere depend on Ports interfaces.

### MauiStartup

#### CCW644_MauiProgramMustContainUseMauiCommunityToolkit - MauiProgram.cs must contain a literal UseMauiCommunityToolkit() call
- Intent: App heads must own CommunityToolkit.Maui initialization so MCT001 can verify it.
- Why this matters: MCT001 only recognizes UseMauiCommunityToolkit() when the call appears literally in CreateMauiApp(). Wrapping or hiding it breaks the analyzer's detection, which causes false-positive warnings in consuming apps that do not add the call themselves.
- How to comply: Add 'builder.UseMauiCommunityToolkit()' directly in CreateMauiApp() in MauiProgram.cs. Use a runtime OperatingSystem guard (not #if) to avoid CA1416 on the net10.0 compatibility leg used by architecture tests.

### MauiStore

#### CCW631_MauiProjectMustDefineStoreFlavorBuildConstants - Maui project must define store flavor build constants
- Intent: A single MAUI codebase should support store-specific publishing via one build flavor switch.
- Why this matters: Centralized build flavor constants reduce duplication and avoid scattering store-channel branching logic.
- How to comply: In <App>.Maui.csproj, define CcwStoreFlavor (default Google) and DefineConstants entries for CCW_STORE_APPLE/CCW_STORE_GOOGLE/CCW_STORE_SAMSUNG/CCW_STORE_HUAWEI.

#### CCW632_StoreSdkDependenciesMustBeIsolated - Store SDK dependencies must be isolated under Platform Store feature
- Intent: GMS/HMS/store SDK usage should be isolated in one tech slice instead of leaking across UI code.
- Why this matters: Isolation keeps store-specific complexity localized and prevents duplicated branching across features.
- How to comply: Move store SDK dependent types to namespace <App>.Maui.Features.Platform.Store.* and expose them through Ports contracts.

#### CCW633_StoreProviderTypesMustImplementPortsContracts - Store provider types must implement Ports contracts
- Intent: Store-specific provider implementations should conform to contracts from the Ports assembly.
- Why this matters: Ports-based contracts keep store variants swappable and prevent UI code from binding to one SDK implementation.
- How to comply: Make store provider classes implement interfaces declared in <App>.Ports and consume those interfaces from higher layers.

### MauiXaml

#### CCW621_XamlFileNamingAndLocationConventions - XAML file naming and location conventions
- Intent: XAML views should be placed under feature view folders with stable naming.
- Why this matters: Consistent XAML placement improves discoverability and feature isolation.
- How to comply: Place XAML files under Features/<Feature>/Views and name them *Page.xaml or *View.xaml.

#### CCW622_XClassMustMatchFolderNamespaceConventions - XAML x:Class namespace must match folder conventions
- Intent: x:Class should align with project root namespace and folder path.
- Why this matters: Folder/namespace alignment avoids partial class mismatches and maintenance drift.
- How to comply: Set x:Class to <RootNamespace>.<FolderPath>.<FileNameWithoutExtension>.

#### CCW623_NoCodeBehindLogicBeyondUiWiring - No code-behind logic beyond UI wiring
- Intent: XAML code-behind may host framework lifecycle wiring, but should not define helper/business logic methods.
- Why this matters: Framework overrides and event handlers are normal UI wiring points. Custom helper methods in code-behind bypass architectural boundaries and weaken testability.
- How to comply: Keep constructors, framework overrides, and event handlers in code-behind minimal. Move custom helper/business methods to ViewModels or MAUI UI services.

#### CCW624_NoXReferenceBindingHacks - No {x:Reference} binding hacks in XAML
- Intent: Avoid x:Reference usage patterns that usually indicate tight view coupling.
- Why this matters: x:Reference-based bindings often bypass clean MVVM boundaries.
- How to comply: Prefer viewmodel bindings, commands, and explicit binding contexts instead of x:Reference.

### Ports

#### CCW111_AllAdaptersMustImplementPortsInterfaces - Adapters must implement exactly one boundary contract
- Intent: Adapter classes should implement one boundary contract from an allowed app or Foundation contract assembly and stay in adapter/platform projects.
- Why this matters: Boundary contracts belong in stable contract assemblies; adapters provide implementations. This keeps adapter vocabulary explicit and reviewable while still allowing the allowed contract-assembly set to evolve with the architecture, including extracted Foundation packages.
- How to comply: Use *Adapter naming for adapter implementations, place them in Adapters.Driven, any Adapters.Driven.* sub-project, or platform assemblies, and implement exactly one allowed boundary contract from Ports.Contracts, app observability contracts, or supported Foundation abstractions.

#### CCW112_PortsMustNotContainImplementationTypes - Ports must not contain implementation types
- Intent: Ports should define contracts, not stateful behavior implementations.
- Why this matters: Keeping Ports contract-only preserves clear adapter boundaries.
- How to comply: Move implementation classes out of Ports into Application or Adapters; keep only interfaces/contracts in Ports.

#### CCW113_PortsMustNotReferenceTechSpecificAssemblies - Ports must not reference tech-specific assemblies
- Intent: Ports should stay technology-neutral.
- Why this matters: Tech-specific dependencies in ports leak framework details into contracts.
- How to comply: Remove Microsoft.Maui and other tech references from Ports; keep ports pure abstractions.

#### CCW114_PortsMustNotContainPureLogicAbstractions - Ports must not contain pure-logic abstractions
- Intent: Ports should model external IO boundaries, not deterministic transformation helpers.
- Why this matters: Mapper/formatter/calculator interfaces in Ports create unnecessary abstraction and adapter sprawl.
- How to comply: Move deterministic transformation contracts/logic to Pure modules; keep Ports focused on real external edges. If truly external, name as I*Port and add to explicit edge allowlist.

#### CCW117_PortsContractsMustUsePortNamingConvention - Ports contracts must use I*Port naming in Ports.Contracts namespace
- Intent: Ports should expose edge contracts with explicit Port vocabulary.
- Why this matters: Consistent naming and namespace placement keeps edges easy to review and prevents internal helper abstractions from drifting into Ports.
- How to comply: Declare Ports interfaces as I*Port under namespace *.Ports.Contracts.*.

#### CCW118_PortImplementationsMustBeSuffixedWithAdapter - Port implementations must be suffixed with Adapter
- Intent: Concrete types implementing I*Port contracts should use explicit Adapter naming.
- Why this matters: Consistent Adapter naming makes edge implementations reviewable and prevents side-patterns.
- How to comply: Rename concrete I*Port implementations to *Adapter and keep them in Adapters.Driven or platform adapter assemblies.

### PureModules

#### CCW801_PureTypesMustBeStaticClasses - Pure* types must be static classes
- Intent: Ensure Pure* modules are stateless and dependency-free by construction.
- Why this matters: Static modules are simplest for deterministic logic and avoid accidental state/DI.
- How to comply: Make the type 'static', remove instance members, and keep only pure static methods.

#### CCW802_PureTypesMustNotContainMutableState - Pure* types must not contain mutable fields/properties/events
- Intent: Pure modules should remain stateless and side-effect free.
- Why this matters: Mutable state undermines deterministic behavior.
- How to comply: Remove mutable members from Pure* types; keep only pure static operations.

#### CCW803_PureTypesMustNotAcceptServiceTypes - Pure* methods must not accept service types
- Intent: Pure modules should not receive service-locator, logging, or DI-style dependencies.
- Why this matters: Service dependencies imply side effects and make pure logic context-dependent.
- How to comply: Replace service parameters with plain data and move orchestration to non-pure modules.

#### CCW804_PureTypesMustNotReferenceTechAssemblies - Pure* types must not reference tech assemblies
- Intent: Pure modules must not depend on MAUI or Microsoft.Extensions infrastructure packages.
- Why this matters: Tech dependencies in pure modules couple deterministic logic to frameworks.
- How to comply: Move framework-dependent code out of Pure* modules.

#### CCW805_DeterministicTransformationTypesMustBePureAndLiveInPrimitives - Deterministic transformation types must be Pure* and live in Primitives
- Intent: Formatting/mapping/calculation helpers should have one deterministic home.
- Why this matters: A single Pure-in-Primitives location removes ambiguous helper placement and keeps handlers/viewmodels thinner.
- How to comply: Move deterministic transformation types to Pure modules in Primitives and rename to Pure*.

#### CCW811_PureTypesMustNotCallDateTimeNow - Pure* types must not call DateTime.Now/UtcNow
- Intent: Prevent hidden time dependency in Pure* modules.
- Why this matters: Time makes logic non-deterministic and hard to test; use ports (IClock) for that.
- How to comply: Remove DateTime.Now/UtcNow usage. Pass time explicitly or use a clock port in non-Pure code.

#### CCW812_PureTypesMustNotCallGuidNewGuid - Pure* types must not call Guid.NewGuid
- Intent: Prevent hidden non-determinism in Pure* modules.
- Why this matters: Guid generation introduces randomness and side effects.
- How to comply: Generate identifiers outside Pure* modules and pass them in explicitly.

#### CCW813_PureTypesMustNotUseRandomApis - Pure* types must not use random APIs
- Intent: Prevent random number generation in pure logic.
- Why this matters: Random APIs make behavior non-repeatable.
- How to comply: Inject randomness as input from non-pure layers.

#### CCW814_PureTypesMustNotCallEnvironmentApis - Pure* types must not call Environment APIs
- Intent: Pure modules must not depend on process/machine environment.
- Why this matters: Environment access introduces hidden external dependencies.
- How to comply: Read environment values outside Pure* code and pass values explicitly.

#### CCW815_PureTypesMustNotUseSystemIo - Pure* types must not use System.IO APIs
- Intent: Pure modules must not perform file system IO.
- Why this matters: IO introduces side effects and environment dependence.
- How to comply: Move IO to adapters and pass data into Pure* methods.

#### CCW816_PureTypesMustNotUseThreadingOrTaskRun - Pure* types must not use threading/timers/Task.Run
- Intent: Pure logic should be synchronous and deterministic.
- Why this matters: Threading primitives introduce timing and scheduling side effects.
- How to comply: Move threading orchestration outside Pure* modules.

#### CCW817_PureTypesMustNotCallMicrosoftExtensionsApis - Pure* types must not call Microsoft.Extensions.* APIs
- Intent: Pure modules must not use DI/config/logging framework APIs.
- Why this matters: Framework service access in Pure* code breaks purity and portability.
- How to comply: Move framework integrations to outer layers and pass plain values into Pure* methods.

#### CCW818_PureTypesMustNotUseReflection - Pure* must not use reflection APIs
- Intent: Pure modules should avoid dynamic member access via reflection, activation or type loading by name (Type.GetType("...")). Reading type identity (GetType().Name, typeof, nameof) is allowed.
- Why this matters: Dynamic member access via reflection, activation (Activator) and type loading by name (Type.GetType("...")) introduce non-obvious dependencies and runtime variability. Reading type identity such as GetType().Name, typeof(T).FullName or nameof is allowed.
- How to comply: Remove reflection-based member access, activation and type loading by name (Type.GetType("...")) from Pure* methods and pass explicit data/contracts. Reading type identity (GetType().Name, typeof, nameof) needs no change.

### Sharing

#### CCW214_SharedProjectsMustNotReferenceAppSpecificProjects - Domain shared projects must not reference app-specific projects
- Intent: Keep domain shared libraries reusable by preventing dependencies on any concrete app.
- Why this matters: If shared projects depend on app projects, reuse becomes impossible and app boundaries leak into shared code.
- How to comply: Remove references from Ccw.<DomainKey>.Shared.* to Ccw.<DomainKey>.<AppKey>.*; move shared abstractions into Shared projects instead.

#### CCW215_AppProjectsMustNotReferenceSiblingApps - App projects must not reference sibling apps in the same domain
- Intent: Prevent direct app-to-app coupling; cross-app reuse must flow through domain shared libraries.
- Why this matters: Direct cross-app references make independent evolution and packaging difficult and violate app boundaries.
- How to comply: Remove references from Ccw.<DomainKey>.<AppA>.* to Ccw.<DomainKey>.<AppB>.* and extract reusable contracts/helpers into Ccw.<DomainKey>.Shared.*.

### SharingPolicy

#### CCW211_CrossFeatureSharingOnlyViaPortsContractsOrPrimitives - Cross-feature sharing allowed only via Ports.Contracts or Primitives
- Intent: Prevent direct feature-to-feature coupling in tech layer.
- Why this matters: Feature boundaries reduce coupling and change blast radius.
- How to comply: Move shared contracts/models to Ports.Contracts or Primitives and remove direct cross-feature references.

#### CCW212_SharedDtoReadModelsMustNotLiveInTech - Shared DTO/read models must not live in Tech projects
- Intent: Tech project should not own shared DTO/read-model contracts.
- Why this matters: Shared contracts belong to neutral layers to avoid UI coupling.
- How to comply: Move shared DTO/read model types to Primitives or Ports.Contracts.

#### CCW213_SharedCommonUtilsProjectsForbidden - Shared/Common/Utils projects are forbidden
- Intent: Only Primitives is allowed as shared container.
- Why this matters: Generic shared buckets accumulate unrelated coupling over time.
- How to comply: Move reusable code to Primitives (or Ports.Contracts where applicable).

### Structure

#### CCW001_AppKeyPrefix - App assemblies must live under Ccw.<DomainKey>.<AppKey>.*
- Intent: Ensure deterministic DomainKey/AppKey discovery and clear separation from non-app CardioCanWait libraries.
- Why this matters: Avoid ambiguity when multiple CardioCanWait.* assemblies exist in the solution.
- How to comply: Rename app projects to Ccw.<DomainKey>.<AppKey>.<Suffix> (e.g., Domain, Ports, Application, Adapters.Driven, Maui).
