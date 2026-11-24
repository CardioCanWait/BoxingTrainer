# Firebase environments

Every environment is named explicitly; there is no implicit default. The build selects one through the required
MSBuild property `CcwEnvironment` (`Dev` or `Prod`). See story BXT-35. Reference setup: CryptoFearGreedTracker (CFGT-0020/0021).

| CcwEnvironment | Firebase project id | Display name | Android package / iOS bundle |
|---|---|---|---|
| `Dev` | `boxingtrainer-dev` | BXT-Dev | `com.cardiocanwait.sports.boxingtrainer.dev` |
| `Prod` | `boxingtrainer-prod` | BXT-Prod | `com.cardiocanwait.sports.boxingtrainer` |

Notes:
- Firebase project ids and package names are immutable.
- Both projects belong to the Cardio Can Wait account (not a personal account) and use its Google Analytics account.
- Per-environment Firebase files live in `firebase/<env>/` (`dev`, `prod`): `android/google-services.json`,
  `ios/GoogleService-Info.plist` and `remoteconfig.template.json`. The Maui project selects them by `CcwEnvironment`; a missing
  selected file fails the build. The API keys inside are Firebase client identifiers, not secrets.
- `.firebaserc` maps the aliases `dev` and `prod` to the project ids; the Builk Remote Config deploy reads it.
- Remote Config templates declare the four `AppUpdate__` parameters as strings (the Builk make-version-required steps need
  them) and the Foundation review parameters.

## Pipeline secrets

Secrets live only in the macOS Keychain, account `cfgt` (never in the repo):

| Entry | Used by |
|---|---|
| `FIREBASE_REMOTECONFIG_SA_DEV` | Deploy Remote Config (dev) |
| `FIREBASE_REMOTECONFIG_SA_PROD` | Deploy Remote Config (prod), make-version-required |
| `FIREBASE_APPDISTRIBUTION_SA_DEV` | Distribute to Firebase App Distribution (Dev), group `dev-testers` |
