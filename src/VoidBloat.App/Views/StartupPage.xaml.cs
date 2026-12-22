using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VoidBloat.App.Services;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class StartupPage : Page
{
    public StartupViewModel ViewModel { get; } = App.Services.GetRequiredService<StartupViewModel>();

    public StartupPage() => InitializeComponent();

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (ViewModel.Items.Count == 0) await ViewModel.RefreshAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await ViewModel.RefreshAsync();

    private void Elevate_Click(object sender, RoutedEventArgs e) => ElevationHelper.RestartAsAdministrator();
}
