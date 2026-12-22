using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class CleanupPage : Page
{
    public CleanupViewModel ViewModel { get; } = App.Services.GetRequiredService<CleanupViewModel>();

    public CleanupPage() => InitializeComponent();

    private async void CleanTemp_Click(object sender, RoutedEventArgs e) => await ViewModel.CleanTempAsync();
    private async void CleanCache_Click(object sender, RoutedEventArgs e) => await ViewModel.CleanCacheAsync();
    private async void CleanLogs_Click(object sender, RoutedEventArgs e) => await ViewModel.CleanLogsAsync();
}