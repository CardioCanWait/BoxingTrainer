using Android.Content;
using AndroidX.DrawerLayout.Widget;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Controls.Platform.Compatibility;
using AndroidToolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform.Handlers;

/// <summary>
/// Exists so that Shell uses SafeShellToolbarTracker for toolbar rendering,
/// keeping the accessibility fix in one place rather than patching every toolbar instance, and
/// ReselectPopToRootShellItemRenderer so that tapping the current bottom tab returns to its root page.
/// </summary>
public sealed class SafeShellRenderer : ShellRenderer
{
    public SafeShellRenderer(Context context)
        : base(context)
    {
    }

    protected override IShellToolbarTracker CreateTrackerForToolbar(AndroidToolbar toolbar)
        => new SafeShellToolbarTracker(this, toolbar, ((IShellContext)this).CurrentDrawerLayout);

    protected override IShellItemRenderer CreateShellItemRenderer(ShellItem shellItem)
        => new ReselectPopToRootShellItemRenderer(this);
}
