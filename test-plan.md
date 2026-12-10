# Test plan

Manual verification for Android startup and notification lifecycle behavior.

## Android startup and notifications

- [ ] On the resolved physical Android phone, force-stop and cold-start the Debug app; confirm it reaches its main screen.
- [ ] In the app menu, open Notifications, grant Android notification permission if prompted, and enable the sample rule. Send the app to the background and reopen it to trigger the sample alert; tap the alert and confirm the app opens its notification route.

The physical-device checks exercise normal startup and notification launch. The architecture suite separately verifies the null-provider fallback and registered-service lookup.
