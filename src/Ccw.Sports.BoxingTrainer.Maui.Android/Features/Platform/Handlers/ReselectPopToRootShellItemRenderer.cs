using Android.OS;
using Android.Views;
using Google.Android.Material.BottomNavigation;
using Google.Android.Material.Navigation;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Platform.Compatibility;
using AView = Android.Views.View;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform.Handlers;

/// <summary>
/// Shell item renderer that makes tapping the bottom tab that is already selected return to that tab's root page. Android's
/// Shell raises no navigation event and does nothing when the current tab is tapped again, so a page pushed over the tab
/// (such as About &amp; Privacy opened from the drawer) stayed on screen while the tab bar still showed the tab as active.
/// It listens for the bottom bar's reselect callback and pops the current section back to its root, which is what iOS does by
/// default. Created by <see cref="SafeShellRenderer"/>; it knows nothing about the app's pages.
/// </summary>
public sealed class ReselectPopToRootShellItemRenderer : ShellItemRenderer, NavigationBarView.IOnItemReselectedListener
{
    /// <summary>Creates the renderer for the Shell it belongs to.</summary>
    public ReselectPopToRootShellItemRenderer(IShellContext shellContext)
        : base(shellContext)
    {
    }

    private BottomNavigationView? _bottomNavigation;

    /// <inheritdoc />
    public override AView OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
    {
        var view = base.OnCreateView(inflater, container, savedInstanceState);
        _bottomNavigation = FindBottomNavigation(view);
        _bottomNavigation?.SetOnItemReselectedListener(this);
        return view;
    }

    /// <inheritdoc />
    public override void OnDestroyView()
    {
        // Detach first so a tap that arrives while the view is being torn down cannot reach this renderer.
        _bottomNavigation?.SetOnItemReselectedListener(null);
        _bottomNavigation = null;
        base.OnDestroyView();
    }

    /// <inheritdoc />
    public async void OnNavigationItemReselected(IMenuItem item)
    {
        var navigation = ShellItem?.CurrentItem?.Navigation;
        if (navigation is null || navigation.NavigationStack.Count <= 1)
        {
            return;
        }

        try
        {
            await navigation.PopToRootAsync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
        {
            // The stack changed while the tap was handled (for example the page was already closing) or the view is gone; nothing is left to pop.
        }
    }

    private static BottomNavigationView? FindBottomNavigation(AView? view)
    {
        if (view is BottomNavigationView bottom)
        {
            return bottom;
        }

        if (view is ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                if (FindBottomNavigation(group.GetChildAt(i)) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }
}
