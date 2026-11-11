# Huawei AppGallery Connect configuration

AGC Remote Configuration (Huawei store flavor only) reads its project settings from `agconnect-services.json`, downloaded from
the AppGallery Connect console (Project settings, General information). HUAWEI Analytics and AGC Crash are not used: Huawei
closed both to new projects (notices of 2024-06-30), so crash reporting and anonymous usage counts instead go through Foundation's Sentry provider.

| CcwEnvironment | Expected file |
|---|---|
| `Dev` | `huawei/dev/android/agconnect-services.json` |
| `Prod` | `huawei/prod/android/agconnect-services.json` |

- The file contains client secrets and API keys. It is **git-ignored and must never be committed**; the developer or the
  pipeline places it before the build. Do not paste its contents into chat, issues or logs.
- When the selected file exists, the Huawei build packages it as the `agconnect-services.json` Android asset. Without the
  AppGallery Connect Gradle plugin the SDK would start with an empty configuration (fetch fails with "client token request
  miss client id"), so Foundation's `AgConnectAssetConfigProvider` (a high-InitOrder content provider, Huawei's lazy-input-stream
  overlay) hands the asset to the SDK before it initializes.
- When it is missing, the Huawei build still compiles and runs and Remote Configuration stays on in-code defaults. Release
  pipelines that publish the Huawei pack must therefore supply the Prod file, otherwise the published app never receives remote values.
- Remote Configuration is not consent-gated (AppGallery Connect offers no consent control for it); disclose it in the privacy policy.
- Out of scope: iOS (HMS does not exist there) and the Huawei Ads integration, which is unchanged.

## Sentry crash reporting (Huawei store flavor only)

Crash reporting and anonymous usage counts on Huawei go through Foundation's Sentry provider behind `ITelemetry`; Google, Samsung and iOS keep
Firebase and do not contain Sentry. It uses Sentry's free Developer plan (one user, 30-day retention, no pay-as-you-go: data above a quota is
dropped): about 5,000 errors per month for crashes and capped non-fatal exceptions, and a separate 5 GB of application metrics for the
`app.event` counters that each analytics event produces (event name plus a few allowed, non-identifying dimensions, capped per app process).
User properties become tags and events also become breadcrumbs on crash reports. This gives event counts and breakdowns in Sentry, not
funnels, retention or user-based active counts. Nothing starts before the user accepts the crash and usage data notice (asked together
with Huawei Ads choices in the first-launch notice and again from the combined Privacy settings). Sentry documents no way to delete single metrics; data expires after 30 days.

| CcwEnvironment | Expected file |
|---|---|
| `Dev` | `huawei/dev/android/sentry-dsn.txt` |
| `Prod` | `huawei/prod/android/sentry-dsn.txt` |

- Create the Sentry project in the **EU (Frankfurt, Germany) region** (sentry.io, Android platform) and put its DSN, one line, in the file.
  Use separate projects (or at least separate environments) for Dev and Prod. Dev debug builds with the DevTooling indicator send nothing.
- The DSN is **git-ignored and must never be committed**; the developer or the pipeline places it before the build. Do not paste it into chat, issues or logs.
- When the file exists, the Huawei build packages it as the `sentry-dsn.txt` Android asset and the provider reads it only after consent.
  When it is missing the Huawei build still compiles and runs with crash reporting idle. Release pipelines that publish the Huawei pack must
  therefore supply the Prod file.
- Disclose Sentry in the privacy policy: crash reports and anonymous usage counts, servers in Germany, and that the app does not collect a name, email or advertising ID. Do not promise that reports can never contain such data: a pattern-based scrubber redacts emails, GUIDs, IPv4 addresses and long numbers from free text, but it cannot recognise names, so personal data must never be put into telemetry in the first place.
