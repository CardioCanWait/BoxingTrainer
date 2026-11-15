#!/usr/bin/env bash
# Regenerates the committed Android widget preview image from the real widget code and refreshes its fingerprint.
#
# Run it after changing how the Android widget looks (the layout, a drawing class, the sample data in PureWidgetPreviewSample). It builds the Debug
# app, runs it on the Android device chosen by ~/.ccw/bin/android-target (the physical phone), asks the app's not-exported
# WidgetPreviewExportReceiver to draw every widget in English with the default style, pulls the PNGs into Resources/drawable-nodpi and updates
# tests/Fixtures/Widgets/preview-fingerprints.json. Review the changed images, then commit them together with the code change.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$ROOT/src/Ccw.Sports.BoxingTrainer.Maui/Ccw.Sports.BoxingTrainer.Maui.csproj"
TARGET="$("$HOME/.ccw/bin/android-target" resolve)"
OUT="$ROOT/src/Ccw.Sports.BoxingTrainer.Maui.Android/Resources/drawable-nodpi"
# The Dev flavour's application id, as the build computes it (it carries the app's own name, so it is not hard-coded here).
PACKAGE="$(dotnet msbuild "$PROJECT" -getProperty:ApplicationId -p:CcwEnvironment=Dev -p:TargetFramework=net10.0-android -nologo)"
DEVICE_DIR="/sdcard/Android/data/$PACKAGE/files/widget-previews"

dotnet build "$PROJECT" -f net10.0-android -c Debug -t:Run -p:CcwEnvironment=Dev -p:AdbTarget="-s $TARGET"

# Let the app finish starting, then clear old exports so a missing widget cannot leave a stale file behind.
sleep 5
adb -s "$TARGET" shell "rm -rf $DEVICE_DIR"
adb -s "$TARGET" shell "run-as $PACKAGE am broadcast --user 0 -a ccw.widget.EXPORT_PREVIEWS -p $PACKAGE"
sleep 5
mkdir -p "$OUT"
adb -s "$TARGET" pull "$DEVICE_DIR/." "$OUT"

python3 "$ROOT/scripts/widget-previews.py" fingerprint
git -C "$ROOT" status --short "$OUT" "$ROOT/tests/Fixtures/Widgets/preview-fingerprints.json"
