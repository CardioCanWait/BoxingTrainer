import Foundation
import SwiftUI

/// The host-written appearance and refresh preferences (the C# `WidgetAppearanceSettings` document). The extension only reads them, and a missing or
/// invalid document falls back to the dark default. Android also applies `backgroundOpacity`; iOS draws the custom colour opaque, so only
/// "system" versus "custom" and the colour matter here.
struct WidgetSettings: Codable, Equatable {
    let settingsVersion: Int
    let backgroundColorHex: String
    let backgroundOpacity: Double
    let refreshIntervalMinutes: Int
    let appleAppearance: String
    var usesSystemAppearance: Bool { appleAppearance == "system" }
    static let defaults = WidgetSettings(settingsVersion: 1, backgroundColorHex: "#1E1E1E", backgroundOpacity: 1, refreshIntervalMinutes: 60)

    init(settingsVersion: Int, backgroundColorHex: String, backgroundOpacity: Double, refreshIntervalMinutes: Int, appleAppearance: String = "custom") {
        self.settingsVersion = settingsVersion
        self.backgroundColorHex = backgroundColorHex
        self.backgroundOpacity = backgroundOpacity
        self.refreshIntervalMinutes = refreshIntervalMinutes
        self.appleAppearance = appleAppearance == "system" ? "system" : "custom"
    }

    private enum CodingKeys: String, CodingKey {
        case settingsVersion, backgroundColorHex, backgroundOpacity, refreshIntervalMinutes, appleAppearance
    }

    init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        self.init(settingsVersion: try values.decode(Int.self, forKey: .settingsVersion),
            backgroundColorHex: try values.decode(String.self, forKey: .backgroundColorHex),
            backgroundOpacity: try values.decode(Double.self, forKey: .backgroundOpacity),
            refreshIntervalMinutes: try values.decode(Int.self, forKey: .refreshIntervalMinutes),
            appleAppearance: (try? values.decode(String.self, forKey: .appleAppearance)) ?? "custom")
    }

    /// Decodes a settings document; nil for a version this build does not know or a value outside the contract's bounds.
    static func decode(_ data: Data) -> WidgetSettings? {
        guard let value = try? JSONDecoder().decode(Self.self, from: data), value.settingsVersion == 1,
              value.backgroundColorHex.range(of: "^#[0-9A-Fa-f]{6}$", options: .regularExpression) != nil,
              value.backgroundOpacity.isFinite, (0...1).contains(value.backgroundOpacity),
              value.refreshIntervalMinutes >= 5, value.refreshIntervalMinutes <= 10_080 else { return nil }
        return value
    }

    var background: Color { usesSystemAppearance ? Color(uiColor: .systemBackground) : Color(hex: backgroundColorHex) }
    var primary: Color { usesSystemAppearance ? .primary : Color(hex: legibleHex("#FFFFFF")) }
    var secondary: Color { usesSystemAppearance ? .secondary : Color(hex: legibleHex("#BBBBBB")) }

    /// Keeps `preferred` when it is readable on the background (sRGB contrast 4.5), otherwise moves it toward black or white until it is;
    /// the same rule as the C# `PureWidgetAppearanceSettings.LegibleForeground`.
    func legibleHex(_ preferred: String) -> String {
        func channels(_ hex: String) -> [Double] {
            let rgb = UInt64(hex.dropFirst(), radix: 16) ?? 0x1E1E1E
            return [Double((rgb >> 16) & 255), Double((rgb >> 8) & 255), Double(rgb & 255)]
        }
        func luminance(_ rgb: [Double]) -> Double {
            let linear = rgb.map { component -> Double in
                let value = component / 255
                return value <= 0.04045 ? value / 12.92 : pow((value + 0.055) / 1.055, 2.4)
            }
            return linear[0] * 0.2126 + linear[1] * 0.7152 + linear[2] * 0.0722
        }
        let background = luminance(channels(backgroundColorHex))
        let target = background > 0.179 ? 0.0 : 255.0
        let original = channels(preferred)
        for step in 0...10 {
            let rgb = original.map { ($0 * (1 - Double(step) / 10) + target * Double(step) / 10).rounded() }
            let level = luminance(rgb)
            if (max(level, background) + 0.05) / (min(level, background) + 0.05) >= 4.5 {
                return String(format: "#%02X%02X%02X", Int(rgb[0]), Int(rgb[1]), Int(rgb[2]))
            }
        }
        return target == 0 ? "#000000" : "#FFFFFF"
    }
}

extension Color {
    /// A colour from `#RRGGBB`; the dark default when the text is not a colour.
    init(hex: String) {
        let value = UInt64(hex.dropFirst(), radix: 16) ?? 0x1E1E1E
        self.init(red: Double((value >> 16) & 255) / 255, green: Double((value >> 8) & 255) / 255, blue: Double(value & 255) / 255)
    }
}
