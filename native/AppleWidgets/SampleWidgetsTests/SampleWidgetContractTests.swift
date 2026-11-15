import Foundation
import SwiftUI
import XCTest
import Widgets

/// Pins the contract between the Swift extension and the C# host: the shared literals, the settings document, the snapshot rules (judged by the
/// same vectors as the C# tests) and the extension-side refresh through the coordinated store.
final class SampleWidgetContractTests: XCTestCase {
    private func temporaryContainer() throws -> URL {
        let url = FileManager.default.temporaryDirectory.appendingPathComponent("sample-widget-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true)
        addTeardownBlock { try? FileManager.default.removeItem(at: url) }
        return url
    }

    func testSharedLiteralsMatchTheHost() {
        XCTAssertEqual(WidgetSharedRepository.appGroup, "group.com.cardiocanwait.sports.boxingtrainer")
        XCTAssertEqual(WidgetSharedRepository.snapshotFilename, "sample.snapshot.json")
        XCTAssertEqual(WidgetSharedRepository.settingsFilename, "sample.settings.json")
        XCTAssertEqual(WidgetSharedRepository.sampleKind, "SampleWidget")
        XCTAssertEqual(SampleWidget().kind, WidgetSharedRepository.sampleKind)
    }

    func testLegacySettingsDocumentEncodesExplicitCustomAppearance() throws {
        let old = Data(##"{"settingsVersion":1,"backgroundColorHex":"#abcdef","backgroundOpacity":0.2,"refreshIntervalMinutes":60}"##.utf8)
        let settings = try XCTUnwrap(WidgetSettings.decode(old))
        let encoded = try XCTUnwrap(JSONSerialization.jsonObject(with: JSONEncoder().encode(settings)) as? [String: Any])
        XCTAssertEqual(encoded["appleAppearance"] as? String, "custom")
        XCTAssertEqual(settings.backgroundOpacity, 0.2)
    }

    func testAppleAppearanceNormalizesAndRoundTrips() throws {
        let old: [String: Any] = ["settingsVersion": 1, "backgroundColorHex": "#abcdef", "backgroundOpacity": 0.2, "refreshIntervalMinutes": 60]
        for appearance: Any in ["system", "custom", "unknown", "SYSTEM", NSNull(), 42] {
            var document = old
            document["appleAppearance"] = appearance
            let value = try XCTUnwrap(WidgetSettings.decode(JSONSerialization.data(withJSONObject: document)))
            XCTAssertEqual(value.usesSystemAppearance, (appearance as? String) == "system")
            XCTAssertEqual(value.appleAppearance, value.usesSystemAppearance ? "system" : "custom")
            XCTAssertEqual(value.backgroundColorHex, "#abcdef")
            XCTAssertEqual(WidgetSettings.decode(try JSONEncoder().encode(value)), value)
        }
    }

    func testSettingsOutsideTheContractAreRejected() {
        for json in [##"{"settingsVersion":2,"backgroundColorHex":"#abcdef","backgroundOpacity":1,"refreshIntervalMinutes":60}"##,
                     ##"{"settingsVersion":1,"backgroundColorHex":"abcdef","backgroundOpacity":1,"refreshIntervalMinutes":60}"##,
                     ##"{"settingsVersion":1,"backgroundColorHex":"#abcdef","backgroundOpacity":1.5,"refreshIntervalMinutes":60}"##,
                     ##"{"settingsVersion":1,"backgroundColorHex":"#abcdef","backgroundOpacity":1,"refreshIntervalMinutes":4}"##,
                     ##"{"settingsVersion":1,"backgroundColorHex":"#abcdef","backgroundOpacity":1,"refreshIntervalMinutes":10081}"##,
                     "{broken"] {
            XCTAssertNil(WidgetSettings.decode(Data(json.utf8)), json)
        }
    }

    func testForegroundKeepsReadableColoursAndMeetsContrastOnLightAndDarkBackgrounds() {
        func luminance(_ hex: String) -> Double {
            let rgb = UInt64(hex.dropFirst(), radix: 16)!
            let linear = [Double((rgb >> 16) & 255), Double((rgb >> 8) & 255), Double(rgb & 255)].map { component -> Double in
                let value = component / 255
                return value <= 0.04045 ? value / 12.92 : pow((value + 0.055) / 1.055, 2.4)
            }
            return linear[0] * 0.2126 + linear[1] * 0.7152 + linear[2] * 0.0722
        }
        XCTAssertEqual(WidgetSettings.defaults.legibleHex("#FF9800"), "#FF9800")
        for background in ["#FFFFFF", "#000000", "#808080", "#1E1E1E", "#FF9800", "#FF5252"] {
            let settings = WidgetSettings(settingsVersion: 1, backgroundColorHex: background, backgroundOpacity: 0.2, refreshIntervalMinutes: 60)
            if background == "#FFFFFF" { XCTAssertEqual(settings.legibleHex("#FFFFFF"), "#666666") }
            for preferred in ["#FFFFFF", "#BBBBBB", "#FF5252", "#FF9800", "#FFC107", "#8BC34A", "#4CAF50"] {
                let first = luminance(background), second = luminance(settings.legibleHex(preferred))
                XCTAssertGreaterThanOrEqual((max(first, second) + 0.05) / (min(first, second) + 0.05), 4.5, background + " / " + preferred)
            }
        }
    }

    func testSystemAppearanceIgnoresTheCustomColour() {
        let system = WidgetSettings(settingsVersion: 1, backgroundColorHex: "#FF9800", backgroundOpacity: 0, refreshIntervalMinutes: 60, appleAppearance: "system")
        XCTAssertEqual(system.background, Color(uiColor: .systemBackground))
        XCTAssertEqual(system.primary, .primary)
        XCTAssertEqual(system.secondary, .secondary)
    }

    /// The same vectors the C# tests read (tests/Fixtures/Widgets/sample-snapshot-vectors.json, copied into this bundle by a build phase).
    func testSnapshotVectorsAreJudgedAsTheFixtureSays() throws {
        let url = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "sample-snapshot-vectors", withExtension: "json"))
        let root = try XCTUnwrap(JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any])
        let vectors = try XCTUnwrap(root["vectors"] as? [[String: Any]])
        XCTAssertFalse(vectors.isEmpty)
        for vector in vectors {
            let name = vector["name"] as? String ?? "?"
            let data = try JSONSerialization.data(withJSONObject: try XCTUnwrap(vector["json"]))
            XCTAssertEqual(SampleSnapshotValidation.decodePayload(data) != nil, vector["valid"] as? Bool, name)
        }
    }

    func testNextContinuesTheCounterFromTheShownState() {
        let first = SampleSnapshotValidation.next(after: nil, now: Date(timeIntervalSince1970: 1_762_776_000))
        let second = SampleSnapshotValidation.next(after: first, now: Date(timeIntervalSince1970: 1_762_776_300))
        XCTAssertEqual(first.refreshCount, 1)
        XCTAssertEqual(second.refreshCount, 2)
        XCTAssertEqual(second.observationUnixSeconds, first.observationUnixSeconds + 300)
    }

    func testRefreshPublishesThroughTheCoordinatedStoreAndCountsUp() throws {
        let repository = WidgetSharedRepository(container: try temporaryContainer())
        var now = Date(timeIntervalSince1970: 1_762_776_000)
        let service = SampleRefreshService(repository: repository, now: { now })

        let first = service.refresh()
        now = now.addingTimeInterval(60)
        let second = service.refresh()

        XCTAssertEqual(first.snapshot?.payload.refreshCount, 1)
        XCTAssertEqual(second.snapshot?.payload.refreshCount, 2)
        XCTAssertEqual(repository.read()?.payload.refreshCount, 2)
        XCTAssertEqual(second.settings, .defaults)
    }

    func testAnOlderPublicationNeverReplacesANewerOne() throws {
        let repository = WidgetSharedRepository(container: try temporaryContainer())
        let newer = SampleSnapshotValidation.next(after: nil, now: Date(timeIntervalSince1970: 1_762_776_600))
        let older = SampleSnapshotValidation.next(after: nil, now: Date(timeIntervalSince1970: 1_762_776_000))

        _ = repository.publish(newer, fetchedAt: Date(timeIntervalSince1970: 1_762_776_600))
        let afterOlder = repository.publish(older, fetchedAt: Date(timeIntervalSince1970: 1_762_776_000))

        XCTAssertEqual(afterOlder?.payload, newer)
    }

    func testTheHostWrittenSettingsDocumentIsReadFromTheContainer() throws {
        let container = try temporaryContainer()
        try Data(##"{"settingsVersion":1,"backgroundColorHex":"#123ABC","backgroundOpacity":0.5,"refreshIntervalMinutes":15,"appleAppearance":"system"}"##.utf8)
            .write(to: container.appendingPathComponent(WidgetSharedRepository.settingsFilename))

        let settings = WidgetSharedRepository(container: container).settings()

        XCTAssertEqual(settings.backgroundColorHex, "#123ABC")
        XCTAssertEqual(settings.refreshIntervalMinutes, 15)
        XCTAssertTrue(settings.usesSystemAppearance)
    }

    func testTimelineUsesTheRefreshedStateAndAsksForTheNextEntryAfterTheSavedInterval() throws {
        let container = try temporaryContainer()
        try Data(##"{"settingsVersion":1,"backgroundColorHex":"#1E1E1E","backgroundOpacity":1,"refreshIntervalMinutes":15}"##.utf8)
            .write(to: container.appendingPathComponent(WidgetSharedRepository.settingsFilename))
        let now = Date(timeIntervalSince1970: 1_762_776_000)
        let timeline = SampleWidgetTimelineProvider.refreshedTimeline(service: SampleRefreshService(repository: WidgetSharedRepository(container: container), now: { now }))

        XCTAssertEqual(timeline.entries.count, 1)
        XCTAssertFalse(timeline.entries[0].preview)
        XCTAssertEqual(timeline.entries[0].result.snapshot?.payload.refreshCount, 1)
        XCTAssertEqual(SampleWidgetTimelineProvider.nextRefreshDate(after: now, settings: timeline.entries[0].result.settings), now.addingTimeInterval(15 * 60))
    }
}
