namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// Names of the App Group and the shared documents through which the iOS host and its WidgetKit extension exchange widget data. The host
/// (<c>Maui.iOS</c>, Foundation's snapshot store) writes them and the Swift extension (<c>native/AppleWidgets</c>) reads them, so each value must equal
/// the constant in <c>WidgetSharedRepository.swift</c> and the App Group of both entitlement files; <c>WidgetNativeContractTests</c> and the XCTests guard that.
/// </summary>
public static class WidgetStorage
{
    /// <summary>The App Group shared by the app and its widget extension.</summary>
    public const string AppGroup = "group.com.cardiocanwait.sports.boxingtrainer";

    /// <summary>File name of the sample widget's snapshot document in the App Group container.</summary>
    public const string SnapshotFileName = "sample.snapshot.json";

    /// <summary>File name of the appearance settings document in the App Group container; written by the host only.</summary>
    public const string SettingsFileName = "sample.settings.json";
}
