#!/bin/bash
# Builds the Swift widget extension and runs its XCTests on an iOS simulator.
#
# The extension links Foundation's native Widgets framework, which ships in the CardioCanWait.Foundation.Widgets.iOS.Native NuGet package; pass the
# folder of its xcframework (restored in the NuGet cache by building the MAUI head), for example
#   ~/.nuget/packages/cardiocanwait.foundation.widgets.ios.native/<version>/w.xcframework
# Set TEST_RUNNER_CCW_PREVIEW_DIR to keep the widget preview image the tests draw (scripts/regenerate-apple-widget-previews.sh does this).
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
if [[ $# != 3 ]]; then
  echo "Usage: $0 SIMULATOR_ID WIDGETS_NATIVE_XCFRAMEWORK_DIRECTORY DERIVED_DATA" >&2
  exit 2
fi
simulator="$1"
framework="$2"
output="$3"
[[ -f "$framework/ios-arm64_x86_64-simulator/Widgets.framework/Widgets" ]] || { echo "Missing package-owned simulator framework in $framework" >&2; exit 1; }
xcodebuild -project "$root/native/AppleWidgets/AppleWidgets.xcodeproj" -scheme AppleWidgetsTests -configuration Debug \
  -destination "platform=iOS Simulator,id=$simulator" -derivedDataPath "$output" \
  "CCW_WIDGETS_FRAMEWORK_SLICE=$framework/ios-arm64_x86_64-simulator" \
  CODE_SIGNING_ALLOWED=YES CODE_SIGN_IDENTITY=- test
