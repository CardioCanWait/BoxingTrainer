# Test plan

Manual verification for Android startup and notification lifecycle behavior.

## Android startup and notifications

- [ ] On the resolved physical Android phone, cold-start the Debug app and confirm it reaches its main screen without a fatal startup failure if lifecycle services are not yet available.
- [ ] Open the app from an Android notification and confirm the app handles the launch without a fatal error; notification routing and channel setup proceed when the MAUI provider is available.

Automated regression coverage: `AndroidLifecycle_ServiceLookupsUseNullSafeResolver` and the `AndroidServiceLookup` null-provider/registered-service tests in the architecture suite.
