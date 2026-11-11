#!/usr/bin/env bash
# Regenerates the committed iOS widget preview image from the real SwiftUI widget view and refreshes its fingerprint.
#
# Run it after changing how the Apple widget looks (the SwiftUI view, the sample in SampleWidgetTimelineProvider.swift or the size in SamplePreviewExportTests).
# It runs the AppleWidgets XCTest suite on an iOS simulator with TEST_RUNNER_CCW_PREVIEW_DIR set, so SamplePreviewExportTests keeps the picture it draws
# (English, dark, the default widget style), copies it into the MAUI head's Platforms/iOS/Resources (the in-app widgets page shows it) and updates
# tests/Fixtures/Widgets/preview-fingerprints.json. Review the changed image, then commit it together with the code change.
#
# Usage: regenerate-apple-widget-previews.sh [SIMULATOR_ID]   (default: the first booted simulator)
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SIMULATOR="${1:-$(xcrun simctl list devices booted | grep -Eo '[0-9A-F]{8}(-[0-9A-F]{4}){3}-[0-9A-F]{12}' | head -1)}"
[[ -n "$SIMULATOR" ]] || { echo "No booted simulator; pass a SIMULATOR_ID." >&2; exit 1; }

# The package-owned native framework comes from the NuGet cache, at the version the iOS project references.
VERSION="$(sed -n 's/.*CardioCanWait.Foundation.Widgets.iOS" Version="\([^"]*\)".*/\1/p' "$ROOT/src/Ccw.Boxing.BoxingTrainer.Maui.iOS/Ccw.Boxing.BoxingTrainer.Maui.iOS.csproj")"
PACKAGES="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
FRAMEWORK="$PACKAGES/cardiocanwait.foundation.widgets.ios.native/$VERSION/w.xcframework"
[[ -d "$FRAMEWORK" ]] || { echo "Restore the iOS project first (dotnet build the Maui.iOS project); missing $FRAMEWORK" >&2; exit 1; }

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
TEST_RUNNER_CCW_PREVIEW_DIR="$WORK/previews" "$ROOT/native/AppleWidgets/test-apple-widgets.sh" "$SIMULATOR" "$FRAMEWORK" "$WORK/derived"

OUT="$ROOT/src/Ccw.Boxing.BoxingTrainer.Maui/Platforms/iOS/Resources"
mkdir -p "$OUT"
cp "$WORK"/previews/widget_preview_*.png "$OUT/"

python3 "$ROOT/scripts/widget-previews.py" fingerprint
git -C "$ROOT" status --short "$OUT" "$ROOT/tests/Fixtures/Widgets/preview-fingerprints.json"
