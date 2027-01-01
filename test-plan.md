# Test plan

An agent runs this plan in the running app, with the skill `release-smoke-test`: for a release the `Release gate` below, and the other sections for the behavior that changed.

## Release gate

The basic flows that have to work on the phone before a version goes to production. No purchase and no taps on advertisements: leave a full-screen ad with Back or its close control only. Nothing of the user's is removed. The one thing that cannot be undone is the short workout, which stays in "History". The texts are those of the English app; in another language use the matching ones.

- **Start:** the app opens on "Home" with a recommended workout. Accept the ads and privacy consent if it appears, pass the first questions with "Skip", and close the news and update pop-ups. In the menu open "About & Privacy"; its tab "About" shows the version under test.
- **Workout:** press "Start" on "Home", then "Start" in the sheet that opens. The workout runs: the clock counts and the round or warm-up is named. "Pause" stops the clock and "Resume" continues it. Press "End" and confirm with "End workout", then press "Done".
- **History and favorites:** "History" lists that workout. In "Workouts" tap the star of a workout that has none: it appears in "Favorites". Remove it again.
- **Widgets:** in the menu open "Widgets". "Available widgets" shows the previews. Then press the large "Add widget" button at the top: the app explains how to add one; close that. Do not press "Add widget" on a preview: some launchers put the widget on the home screen without asking (remove it if that happened).
- **Notifications:** in the menu open "Notifications". First look in Android's settings for the app whether notifications are allowed. If they are not, do not change that: only open the page and see "Sample alert". If they are, note whether "Sample alert" is on, turn it on, and set it back as it was.
- **Log:** at the end the log of the app's process shows no crash, no Java class or method error, no "not responding" and no error about playing sound.

## iOS startup

- [ ] Cold-start the app through its UIKit scene and confirm the first screen is usable. Check for one `Remote config startup=` entry in the app log. Background and reopen the same process, then confirm the app is usable and no second startup entry appears.

## Android startup and notifications

- [ ] On the resolved physical Android phone, force-stop and cold-start the Debug app; confirm it reaches its main screen.
- [ ] In the app menu, open Notifications, grant Android notification permission if prompted, and enable the sample rule. Send the app to the background and reopen it to trigger the sample alert; tap the alert and confirm the app opens its notification route.
- [ ] [Android] Set the phone's language to Hebrew, then to Indonesian; confirm the description of the menu button (TalkBack or a `uiautomator` dump) and the name of the app's widget in the launcher's widget list are not in English. Restore the language.

## Usage telemetry

- [ ] Validate Firebase delivery with a telemetry-enabled Dev build. In GA4, check the event-scoped fields `action_id`, `ui_screen`, `can_scroll` and `depth_percent` alongside the built-in screen class. Do not send test traffic to the production property.
- [ ] With analytics allowed, switch between Home, Workouts, Favorites and History and open About & Privacy, Workout Summary and Widgets. Confirm each shows a distinct logical `screen_view` name (the Shell route), never a native renderer or activity name.
- [ ] Tap a few controls (Start on Home, a workout card, a favorite star, Pause and Skip during a workout, Save on the privacy page) and confirm one `ui_action` per activation with IDs such as `home_page.start_recommended`, `catalog_page.toggle_favorite`, `active_workout_page.pause_or_resume`. Confirm no workout names, titles or user text appear. Switches, checkboxes, radio buttons, sliders and pickers emit no action event by design.
- [ ] Scroll About & Privacy, the Workout Summary, the Widgets page and Customize (and open the punch guide from Coach settings and scroll its cards) to the bottom, drag back up and scroll down again. Confirm each `ui_scroll_depth` milestone (25, 50, 75, 100) appears at most once per opening, `ui_scroll_available` reports `can_scroll=true` when the content overflows and waits for the release notes or summary to load, and reopening the page starts a new visit. On Customize, open and close a value picker (rounds, length or rest) while scrolled: it must not end the visit or repeat a milestone; leaving the page ends it. A page that fits the screen reports `can_scroll=false` and never 100.
- [ ] Decline or withdraw analytics consent, then repeat navigation, taps and scrolling. Confirm none of the new events are collected and every control keeps working.
- [ ] On Huawei builds the shared Sentry backend receives only event counts and the screen name of `screen_view`; `action_id`, `ui_screen`, `can_scroll` and `depth_percent` are not on its parameter allowlist, so do not expect action or scroll detail there.

The physical-device checks exercise normal startup and notification launch. The architecture suite separately verifies the null-provider fallback and registered-service lookup.
