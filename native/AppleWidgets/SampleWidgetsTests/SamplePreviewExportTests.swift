import Foundation
import SwiftUI
import WidgetKit
import XCTest

/// Draws the widget with the same sample data WidgetKit's gallery uses and, when CCW_PREVIEW_DIR is set (as TEST_RUNNER_CCW_PREVIEW_DIR for
/// xcodebuild), keeps the picture as `widget_preview_sample.png`: the image the in-app widgets page shows on iOS. It comes from the real SwiftUI
/// view, so a changed widget changes its picture; `scripts/regenerate-apple-widget-previews.sh` runs this and refreshes the committed copy, and the
/// fingerprint test fails when the widget's sources changed without it. Without the variable the test still renders, so a widget that cannot be
/// drawn from its sample fails the suite.
@MainActor
final class SamplePreviewExportTests: XCTestCase {
    private static let small = CGSize(width: 158, height: 158)
    /// iOS clips widgets to rounded corners and keeps its content inside a margin; the picture does the same so it looks like the widget on the Home Screen.
    private static let cornerRadius: CGFloat = 22
    private static let margin: CGFloat = 16

    private func englishBundle() throws -> Bundle {
        let catalog = Bundle(for: Self.self)
        return try XCTUnwrap(Bundle(path: XCTUnwrap(catalog.path(forResource: "en", ofType: "lproj"))))
    }

    func testSampleIsDeterministicAndShowsThePreviewCounter() throws {
        let entry = SampleWidgetSample.entry(at: Date(timeIntervalSince1970: 1_762_776_000))
        XCTAssertEqual(entry.result.snapshot?.payload.refreshCount, SampleWidgetSample.refreshCount)
        XCTAssertTrue(entry.preview)
        XCTAssertEqual(entry.result.settings, .defaults)
    }

    func testWidgetDrawsFromItsGallerySample() throws {
        let framed = ZStack { Color(hex: "#1E1E1E"); SampleWidgetView(entry: SampleWidgetSample.entry(at: SampleWidgetSample.previewMoment)).padding(Self.margin) }
            .frame(width: Self.small.width, height: Self.small.height)
            .clipShape(RoundedRectangle(cornerRadius: Self.cornerRadius, style: .continuous))
            .environment(\.colorScheme, .dark).environment(\.locale, Locale(identifier: "en_US")).environment(\.timeZone, TimeZone(identifier: "UTC")!).environment(\.widgetBundle, try englishBundle())
        let renderer = ImageRenderer(content: framed)
        renderer.scale = 3
        let image = try XCTUnwrap(renderer.uiImage)
        XCTAssertEqual(image.size.width, Self.small.width)
        if let directory = ProcessInfo.processInfo.environment["CCW_PREVIEW_DIR"], let data = image.pngData() {
            try FileManager.default.createDirectory(atPath: directory, withIntermediateDirectories: true)
            try data.write(to: URL(fileURLWithPath: directory).appendingPathComponent("widget_preview_sample.png"))
        }
    }
}
