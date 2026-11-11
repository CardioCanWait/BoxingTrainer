import Foundation
import XCTest

/// Verifies the compiled widget catalog, so a missing key cannot silently fall back to English or show its key to the user.
final class LocalizationCoverageTests: XCTestCase {
    /// Norwegian is declared as "no" in the catalog and compiled by Xcode into nb.lproj, so the compiled name is used here.
    private let cultures: Set<String> = ["en", "es", "pt-BR", "fr", "de", "ja", "ko", "zh-Hans", "zh-Hant", "ar", "id", "tr", "vi", "th", "hi", "it", "nl", "pl", "uk", "ru", "ms", "fil", "cs", "ro", "el", "sv", "da", "nb", "fi", "he"]
    private let keys = ["widget_provider_label", "widget_sample_description", "widget_sample_refreshes_label", "widget_updated_format %@", "widget_no_data"]

    func testTheCatalogIsCompiledForEveryRequiredCulture() {
        let compiled = Set(Bundle(for: Self.self).localizations.filter { $0 != "Base" })
        XCTAssertTrue(cultures.isSubset(of: compiled), "Missing: \(cultures.subtracting(compiled).sorted())")
    }

    func testEveryKeyResolvesInEveryCulture() throws {
        let catalog = Bundle(for: Self.self)
        for culture in cultures.sorted() {
            let bundle = try XCTUnwrap(Bundle(path: XCTUnwrap(catalog.path(forResource: culture, ofType: "lproj"))), culture)
            for key in keys {
                let value = bundle.localizedString(forKey: key, value: "\u{1}missing", table: nil)
                XCTAssertNotEqual(value, "\u{1}missing", "\(culture): \(key)")
                XCTAssertNotEqual(value, key, "\(culture): \(key) shows its key")
                if key.contains("%@") { XCTAssertTrue(value.contains("%@"), "\(culture): \(key) lost its placeholder") }
            }
        }
    }
}
