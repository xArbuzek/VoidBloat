using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using VoidBloat.App.Views;

namespace VoidBloat.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        SystemBackdrop = CreateBackdrop();
        TrySetWindowIcon();

        RootGrid.RequestedTheme = ElementTheme.Dark; // dark by default, light available via the pane footer
        Nav.SelectedItem = Nav.MenuItems[0];
        ContentFrame.Navigate(typeof(DashboardPage));
    }

    /// <summary>Sets the taskbar / window icon. Silently ignored if the icon file is missing.</summary>
    private void TrySetWindowIcon()
    {
        try
        {
            var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "VoidBloat.ico");
            if (File.Exists(icon)) AppWindow.SetIcon(icon);
        }
        catch
        {
            // The icon is cosmetic; never fail startup because of it.
        }
    }

    /// <summary>Mica on Windows 11, Acrylic where Mica is unsupported, otherwise a normal solid background (Windows 10 older builds).</summary>
    private static SystemBackdrop? CreateBackdrop()
    {
        if (MicaController.IsSupported()) return new MicaBackdrop();
        if (DesktopAcrylicController.IsSupported()) return new DesktopAcrylicBackdrop();
        return null;
    }

    /// <summary>Called by other pages (e.g. Dashboard) to jump to System Optimization with a profile pre-selected.</summary>
    public void NavigateToOptimization(string? profile)
    {
        Nav.SelectedItem = Nav.MenuItems[1];
        ContentFrame.Navigate(typeof(TweaksPage), profile);
    }

    private void Nav_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        switch ((args.InvokedItemContainer?.Tag as string))
        {
            case "dashboard": ContentFrame.Navigate(typeof(DashboardPage)); break;
            case "optimization": ContentFrame.Navigate(typeof(TweaksPage)); break;
            case "debloat": ContentFrame.Navigate(typeof(DebloatPage)); break;
            case "startup": ContentFrame.Navigate(typeof(StartupPage)); break;
            case "cleanup": ContentFrame.Navigate(typeof(CleanupPage)); break;
            case "network": ContentFrame.Navigate(typeof(NetworkPage)); break;
        }
    }

    private void LightThemeSwitch_Toggled(object sender, RoutedEventArgs e) =>
        RootGrid.RequestedTheme = LightThemeSwitch.IsOn ? ElementTheme.Light : ElementTheme.Dark;
}
