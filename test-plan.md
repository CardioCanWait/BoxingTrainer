# Test plan

Manual verification for Android startup and notification lifecycle behavior.

## Android startup and notifications

- [ ] On the resolved physical Android phone, force-stop and cold-start the Debug app; confirm it reaches its main screen.
- [ ] Open the app from an Android notification; confirm it reaches the main screen and handles the notification route.

The physical-device checks exercise normal startup and notification launch. The architecture suite separately verifies the null-provider fallback and registered-service lookup.
