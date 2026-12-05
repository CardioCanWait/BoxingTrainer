# AGENTS.md

> GENERATED FILE: produced by CardioCanWait.ArchiTools.AgentsGen.

# Localization, Where applicable
- Inspect localization related architecture rules
- Check ignored files in the localization related tests, so that you dont produce unneeded resources
- Be sure to provide proper context info for translation of every string key, either in dedicated attribute of resource file or at least as a comment
- This applies to every resource location, not only AppResources.resx: Android strings.xml, widget/provider strings, and any other user-facing resource source must also carry translator context
- Every translatable base resource requires `ccw-localization-max-chars: N` alongside its translator context. `N` is a positive maximum count of Unicode text elements and the architecture rule enforces it against the source and every localized value.
- Choose source wording that fits its actual UI before recording the limit. Translate within that limit using concise equivalent wording or established abbreviations while preserving meaning and placeholders; flag any language where a faithful translation cannot fit.
- Mark truly invariant RESX strings with `ccw-localization-invariant:`; Android strings that must not be localized should use `translatable="false"`.
- For Android widget/local platform UI, do not leave user-facing literals in .axml layouts or widget UI update code; use Android string resources instead
- If a resource string is invariant brand text, keep the same value across all locales and mark it as non translatable when the platform supports that (for Android strings.xml use translatable="false")
- For localized Android strings.xml files, keep the same set of keys as the base values/strings.xml file
- create localization files for all of the following languages: 
English,Spanish,Portuguese (Brazil),French,German,Japanese,Korean,Chinese (Simplified),Chinese (Traditional),Arabic,Indonesian,Turkish,Vietnamese,Thai,Hindi,Italian,Dutch,Polish,Ukrainian,Russian,Malay,Filipino,Czech,Romanian,Greek,Swedish,Danish,Norwegian,Finnish,Hebrew

# People images (Home cards, store and page assets)
- The Cardio Can Wait main page lives in the pages repository (`~/repos/apps/pages`; run `git fetch` and read `origin/master`, the local checkout can lag). The Boxing Trainer sub page is `boxingtrainer/` there, and `boxingtrainer/assets/` holds the existing people images (`focus-athletes.webp`, `discipline-training-v2.webp`, `shadowboxing.webp`, `boxing-hero.jpg`). Use them as the style reference for any new people image.
- Brief for generated people images: athletic people of both genders in UFC or Muay Thai competition outfits (black fight shorts with gold trim, sports tops, boxing or MMA gloves), in a dark moody gym with cool blue rim light and haze.
- Never put brand names such as UFC in the prompt: the model prints the logo on the clothes. Ask for "plain black MMA competition fight shorts with gold side stripes and no lettering" and check every result for text or logos before using it.
- Generate through an OpenRouter image model, with the API key read from the macOS Keychain only (service `openrouter-tts`, account `openrouter-api-key`; never print it); ask the user before spending credits. The BXT-32 goal card images used `google/gemini-3.1-flash-image` (about 0.07 USD per image). Note the generator in a comment next to the `MauiImage` include.

> TEMPLATE SOURCE: maintain this file as high-level target-app AGENTS baseline. It is merged with TargetApp-AGENTS.manual.md when generating app AGENTS.md.

## Architecture Overview
- App identity: `Ccw.<DomainKey>.<AppKey>`.
- Discovery convention: `Ccw.<DomainKey>.<AppKey>.<Suffix>`.
- Shared domain libraries convention: `Ccw.<DomainKey>.Shared.<Suffix>`.
- Required reading: `AGENTS.architecture.md`.
- When discussing architecture rules with the user, cite the full rule key with short name, not a bare ID.
- Example: use `CCW301_CommandsAndQueriesMustLiveInApplication`, not just `CCW301`.

## Expected App Layout
- Core projects:
  - `Ccw.<DomainKey>.<AppKey>.Domain`
  - `Ccw.<DomainKey>.<AppKey>.Primitives` (optional but recommended)
  - `Ccw.<DomainKey>.<AppKey>.Ports`
  - `Ccw.<DomainKey>.<AppKey>.Application`
  - `Ccw.<DomainKey>.<AppKey>.Adapters.Driven` (optional)
  - `Ccw.<DomainKey>.<AppKey>.CompositionRoot` (required exact shared wiring root)
- Optional platform wiring projects use only `.CompositionRoot.Android`, `.CompositionRoot.iOS`, or `.CompositionRoot.Windows`; arbitrary suffixes are forbidden.
- Shared and platform composition roots declare only static wiring classes; runtime implementation types and contracts belong to core, Ports or adapters.
- Tech heads (zero/one/many):
  - `Ccw.<DomainKey>.<AppKey>.Maui`
  - `Ccw.<DomainKey>.<AppKey>.Web` (optional)
  - `Ccw.<DomainKey>.<AppKey>.Wpf` (optional)
- Architecture tests (per app):
  - `Ccw.<DomainKey>.<AppKey>.Tests.Architecture`

## CQS Entry Point
- Define feature `*Service` classes in `<App>.Application` and expose use cases via `Handle(*Command|*Query, ...)`.
- ViewModels should depend on app-facing collaborators such as Application `*Service` classes, coordinators, or facades, and may also depend directly on `ILogger<T>`, `ISettingsPort`, and `INavigationPort` for genuinely screen-local concerns.
- Do not inject handlers, `IServiceProvider`, adapter implementations, or any other `I*Port` directly into ViewModels.
- Do not use dynamic member access via reflection in `<App>.Application` (enumerating members, getting/setting values, invoking members, `Activator`, `Type.GetType("...")` type loading by name); reading type identity (`GetType().Name`, `typeof`, `nameof`) is allowed. Keep use-case wiring explicit.

## Deterministic Logic Placement
- Put deterministic formatting/mapping/conversion/calculation logic in `Pure*` modules under `<App>.Primitives`.
- Avoid duplicate helper homes in `Application`, heads, `Adapters.*`, `Ports`, or `CompositionRoot`.
- Keep services focused on orchestration and delegate deterministic transformations to `Primitives.Pure*`.

## Multi-Head Rules
- Heads must not reference each other directly (`Maui` -> `Web`, `Web` -> `Maui`, etc. are forbidden).
- Shared logic should live in app core layers or `Ccw.<DomainKey>.Shared.*`.
- MAUI-specific rules apply only when a `.Maui` head exists.
- Platform API usage belongs only in platform assemblies:
  - `Ccw.<DomainKey>.<AppKey>.Maui.Android`
  - `Ccw.<DomainKey>.<AppKey>.Maui.iOS`
  - `Ccw.<DomainKey>.<AppKey>.Maui.Windows`
- Shared `<App>.CompositionRoot` or the matching `.CompositionRoot.Android/.iOS/.Windows` may reference concrete native adapters. A platform root cannot reference another platform's adapters.
- SDK MAUI head bootstrap may call static platform composition entry points; UI/Application/core layers use Ports interfaces and never construct native adapters directly.
- Native platform assemblies are adapter layers: they must not reference Application, composition roots or SDK heads. Native API usage remains isolated to `.Maui.Android/.iOS/.Windows`, including when platform composition projects exist.

## Domain Shared Libraries
- `Ccw.<DomainKey>.Shared.*` must not reference any app-specific projects.
- App projects may reference `...<DomainKey>.Shared.*`.
- No direct cross-app references in the same domain:
  - `Ccw.<DomainKey>.<AppA>.*` must not reference `...<DomainKey>.<AppB>.*`.
  - Reuse must flow through `...<DomainKey>.Shared.*`.

## Ports and Adapters Scope
- Use `Ports` only for true external IO boundaries.
- Do NOT introduce new ports for internal deterministic logic or UI orchestration flow.
- Navigation/routing/ad-gate concerns belong to MAUI-local UI orchestration services under `<App>.Maui.UiServices.*` (not to new ports).
- Do not model deterministic helper abstractions in `Ports` (`*Formatter/*Mapper/*Converter/*Calculator/*Presenter/*Transformer/*Deriver/*Projection`).
- Keep direct IO API usage (`HttpClient`, `System.IO`, SQLite, device storage/platform APIs) only in `Adapters.Driven` or MAUI platform adapter assemblies.

## Conditional Compilation Guardrails
- Allow C# preprocessor directives only for approved ads/store symbols (`CCW_ADS_*`, `CCW_STORE_*`).
- Avoid arbitrary compilation flags (`DEBUG`, custom feature toggles) in app code.
- Keep `.csproj` `Condition` usage constrained to approved ads/store build dimensions only.

## MAUI Multi-Store Strategy
- Use one MAUI codebase with one build flavor switch: `CcwStoreFlavor`.
- Supported values: `Google` (default), `Samsung`, `Huawei`, `Apple`.
- Build constants:
  - `CCW_STORE_GOOGLE`
  - `CCW_STORE_SAMSUNG`
  - `CCW_STORE_HUAWEI`
  - `CCW_STORE_APPLE`
- Keep store SDK usage isolated under `Maui.Features.Platform.Store.*`.
- Expose store capabilities via Ports contracts and keep Application/Domain store-agnostic.

## Ads Package Variants
- Use one ads mode switch in MAUI project: `CcwAdsMode`.
- Supported values: `Disabled` (default), `AdMob`, `Huawei`.
- Build constants:
  - `CCW_ADS_DISABLED`
  - `CCW_ADS_ADMOB`
  - `CCW_ADS_HUAWEI`
- Dedicated ads projects:
  - `<App>.Maui.Ads.Core`
  - `<App>.Maui.Ads.AdMob`
  - `<App>.Maui.Ads.Huawei`
- Keep ads projects physically under `src/Ads` and grouped in solution folder `src/Ads`.
- Keep no-op/default ads implementation in `<App>.Maui.Ads.Core` (no separate `Disabled` project).
- Keep ads SDK usage isolated in ads projects only.
- In `<App>.Maui.csproj`, keep ads project references conditional by `CcwAdsMode` and `CcwStoreFlavor`.
- Keep store/ads build-flag-driven selection logic in `<App>.CompositionRoot`.

## Multi-Targeting for Architecture Tests
- `<App>.CompositionRoot` and `<App>.Maui` multi-target `net10.0-android` + a plain .NET leg (e.g. `net8.0` or `net10.0`).
- The plain leg compiles as a library, enabling `Tests.Architecture` to load and inspect types without the Android SDK.
- Android-only projects (`Platform.Android`, `Ads.AdMob.Android`) are excluded from the plain leg via `$(TargetFramework)` conditions in CompositionRoot.
- Conditional references in `.csproj` must be organized into two labeled comment blocks:
  - **ARCHITECTURE TEST COMPATIBILITY** — multi-target `<TargetFrameworks>`, `OutputType` override for the plain leg.
  - **ARTIFACT BUILD CONDITIONALS** — `$(TargetFramework)`/`$(CcwStoreFlavor)`/`$(CcwAdsMode)`-gated project references.
- New conditional elements must go into the appropriate block so intent stays clear.

## CI Publishing Pattern
- Run architecture tests and unit tests before publishing.
- For NuGet/package-producing changes and other release-facing packaging validation, do not rely only on ad hoc local `dotnet build`/`dotnet pack`. If the repo participates in the BuildKit/local pipeline flow, also trigger the BuildKit pipeline in the standard way (typically by push) and treat that pipeline result as the authoritative packaging verification.
- Build matrix by `CcwStoreFlavor` and `CcwAdsMode`.
- Example publish command:
  - `dotnet publish src/Ccw.<DomainKey>.<AppKey>.Maui/Ccw.<DomainKey>.<AppKey>.Maui.csproj -c Release -f net10.0-android -p:CcwStoreFlavor=Google -p:CcwAdsMode=Disabled`
- Keep deployments conditional (tag/manual input), so one release can target one or many stores.

## Required Reading
- Read `AGENTS.architecture.md` before architectural changes.
- Prefer fixing architecture in code over suppression; suppression is a last resort with justification.

# Coach voice recordings
- The voice for new and re-recorded coach lines is the one whose `voice-generation/<locale>/<voice>/voice.json` has `recordNewPhrases: true` (now Graham, Fish Audio, also the app's default voice). Each voice has its own folder with that file, which only says who speaks: character, provider (Fish Audio or ElevenLabs), model, voice id, source page, and whether it is the default or incomplete. Read it before recording anything; add a new voice as a new folder with its own `voice.json`.
- Wordings live once per locale in `voice-generation/<locale>/tones/normal.json`, `energetic.json` and `relaxing.json`, shared by all voices. Each tone file holds its description, the instruction sent to the model and, per phrase key, one or more wordings (write the text exactly as it should be said). The request sent is `[instruction] wording` (Fish Audio syntax; another provider may need its own).
- After editing run `python3 scripts/generate-voice-pack.py voice-generation/en-us/graham` (use `--dry-run` first). It records only what is missing or changed, removes what is no longer listed, trims, and writes the pack's `audio-manifest.json`, the only file the app reads (files, measured lengths, SHA-256). It spends OpenRouter credits: ask the owner first. Unit tests check that every complete voice has every recording, that each index matches its files and that the tone files cover what the app can say.
- Workout commands (technique names, called combinations, round commands) are to be spoken fast: a quick, clipped way of talking, never slow speech. Ask for that in the tone instruction and choose short wordings. The current recordings are not fast enough, so the app plays commands at `PureSpeechSpeed.AtNormalPace` (slightly faster still at faster paces); when they are re-recorded fast, set it back to 1 so they are not sped up twice.
- Which tone the app asks for is one table, `PureCoachTone`: rounds are energetic except the listed informative lines and encouragement; lead-in, warm-up, rests and closing normal; cool-down relaxing. Never normalise loudness: quiet lines are meant to be quieter.

# Store listing & privacy policy
- The Boxing Trainer app page lives on cardiocanwait.com (`https://www.cardiocanwait.com/boxingtrainer/`; privacy policy: `https://www.cardiocanwait.com/boxingtrainer/privacy.html`), and that page hosts the privacy policy.
- Use that page URL as the app website, and the same page as the privacy policy URL, in store consoles (Google Play Console etc.).
- The store developer account is Cardio Can Wait (not the personal Google account of Bartosz Jarmuz); always drive the browser session signed in as Cardio Can Wait.
