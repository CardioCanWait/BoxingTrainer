using AndroidX.DrawerLayout.Widget;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Controls.Platform.Compatibility;
using AndroidToolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Platform.Handlers;

/// <summary>
/// Exists so that toolbar icon accessibility text comes from Android string resources
/// (values/strings.xml) rather than MAUI's default hard-coded English strings —
/// supporting localization of navigation accessibility labels.
/// </summary>
public sealed class SafeShellToolbarTracker : ShellToolbarTracker
{
    public SafeShellToolbarTracker(IShellContext shellContext, AndroidToolbar toolbar, DrawerLayout drawerLayout)
        : base(shellContext, toolbar, drawerLayout)
    {
    }

    protected override void UpdateToolbarIconAccessibilityText(AndroidToolbar toolbar, Shell shell)
    {
        toolbar.NavigationContentDescription = CanNavigateBack
            ? global::Android.App.Application.Context.GetString(Resource.String.navigation_up)
            : global::Android.App.Application.Context.GetString(Resource.String.navigation_open_drawer);
    }
}
