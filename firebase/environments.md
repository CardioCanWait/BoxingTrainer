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

Secrets live only in the macOS Keychain, account `cfgt` (never in the repo). The Builk scripts read one entry per fixed name,
and the account is shared with CryptoFearGreedTracker, so **each entry is one service-account key shared by both apps**.
Never replace an entry with a key that only has access to one app's projects, and check which entries already exist before
using `add-generic-password -U` (it overwrites).

| Entry | Service account (key holder) | Access granted | Used by |
|---|---|---|---|
| `FIREBASE_REMOTECONFIG_SA_DEV` | `ccw-remoteconfig-deployer@cfgt-dev.iam.gserviceaccount.com` | `roles/cloudconfig.admin` on `cfgt-dev` and `boxingtrainer-dev` | Deploy Remote Config (dev) |
| `FIREBASE_REMOTECONFIG_SA_PROD` | `ccw-remoteconfig-deployer@cryptofeargreedtracker.iam.gserviceaccount.com` | `roles/cloudconfig.admin` on `cryptofeargreedtracker` and `boxingtrainer-prod` | Deploy Remote Config (prod), make-version-required |
| `FIREBASE_APPDISTRIBUTION_SA_DEV` | `builk-app-distribution@cfgt-dev.iam.gserviceaccount.com` | `roles/firebaseappdistro.admin` on `cfgt-dev` and `boxingtrainer-dev` | Distribute to Firebase App Distribution (Dev), group `dev-testers` |

To rotate a key, create a new key for the service account in the table and store it in the same entry, then verify it
against both apps' projects with `GOOGLE_APPLICATION_CREDENTIALS` pointing at the key file:
`firebase remoteconfig:get --project <id>` for the two Remote Config entries and
`firebase appdistribution:group:list --project <id>` for the App Distribution entry (`<id>` is each app's dev or prod project).
