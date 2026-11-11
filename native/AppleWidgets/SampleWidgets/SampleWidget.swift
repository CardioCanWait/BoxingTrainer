import SwiftUI
import WidgetKit

/// The starter's one iOS widget: how many times it refreshed and when, in the colour the user chose on the widgets page (or the system look).
/// Strings come from `Localizable.xcstrings`; the picker name and description are the same texts the Android widget uses.
struct SampleWidget: Widget {
    let kind = WidgetSharedRepository.sampleKind
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: kind, provider: SampleWidgetTimelineProvider()) { entry in
            SampleWidgetView(entry: entry)
        }
        .configurationDisplayName(Text("widget_provider_label"))
        .description(Text("widget_sample_description"))
        .supportedFamilies([.systemSmall, .systemMedium])
    }
}

/// Draws the widget for one entry; tests and the preview exporter render it directly with a language bundle from the environment.
struct SampleWidgetView: View {
    @Environment(\.widgetBundle) private var bundle
    @Environment(\.locale) private var locale
    @Environment(\.timeZone) private var timeZone
    @ScaledMetric(relativeTo: .caption) private var titleSize = 10.0
    @ScaledMetric(relativeTo: .title2) private var valueSize = 24.0
    @ScaledMetric(relativeTo: .caption) private var detailSize = 12.0
    @ScaledMetric(relativeTo: .caption2) private var statusSize = 8.0
    let entry: SampleEntry
    private var settings: WidgetSettings { entry.result.settings }
    private var payload: SampleSnapshot? { entry.result.snapshot?.payload }

    var body: some View {
        VStack(alignment: .leading, spacing: 5) {
            Text("widget_provider_label", bundle: bundle).font(.system(size: titleSize, weight: .bold)).foregroundStyle(settings.secondary)
            if let payload {
                Text(payload.refreshCount, format: .number).font(.system(size: valueSize, weight: .bold)).foregroundStyle(settings.primary)
                Text("widget_sample_refreshes_label", bundle: bundle).font(.system(size: detailSize)).foregroundStyle(settings.secondary)
                Text("widget_updated_format \(payload.observationDate.formatted(Date.FormatStyle(date: .abbreviated, time: .shortened, locale: locale, timeZone: timeZone)))", bundle: bundle)
                    .font(.system(size: statusSize)).foregroundStyle(settings.secondary)
            } else {
                Text("widget_no_data", bundle: bundle).font(.system(size: detailSize)).foregroundStyle(settings.primary)
            }
            Spacer(minLength: 0)
        }
        .minimumScaleFactor(0.7)
        .containerBackground(for: .widget) { settings.background }
    }
}

private struct WidgetBundleKey: EnvironmentKey { static let defaultValue: Bundle = .main }

extension EnvironmentValues {
    /// The bundle the widget's strings are looked up in; the extension's own bundle by default, a language bundle in tests and previews.
    var widgetBundle: Bundle {
        get { self[WidgetBundleKey.self] }
        set { self[WidgetBundleKey.self] = newValue }
    }
}
