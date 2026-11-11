using Android.Content;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Looks up widget resources (layouts, view ids, strings) by name at runtime. Widget code runs in a receiver, not an activity, and the same
/// code path serves every store and environment flavour whose generated resource ids differ, so names are resolved against the running
/// package instead of the generated <c>Resource</c> class. Strings come from the default resources, which already follow the system or
/// per-app language, so no language override needs to be carried into the widget process. Used by the provider, the preview factory
/// and the pin adapter.
/// </summary>
internal static class WidgetAndroidResources
{
    /// <summary>The resource id of the layout called <paramref name="name"/>, or 0 when the package has none.</summary>
    public static int Layout(Context context, string name) => Resolve(context, name, "layout");

    /// <summary>The resource id of the view id called <paramref name="name"/>, or 0 when the package has none.</summary>
    public static int Id(Context context, string name) => Resolve(context, name, "id");

    /// <summary>The resource id of the string called <paramref name="name"/>, or 0 when the package has none.</summary>
    public static int String(Context context, string name) => Resolve(context, name, "string");

    /// <summary>The localized string called <paramref name="name"/>; the name itself when the string does not exist, so a missing key is visible instead of blank.</summary>
    public static string GetString(Context context, string name)
    {
        var id = String(context, name);
        return id <= 0 ? name : context.GetString(id) ?? name;
    }

    internal static int Resolve(Context context, string name, string type)
        => context.Resources?.GetIdentifier(name, type, context.PackageName) ?? 0;
}
