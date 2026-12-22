using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class DashboardPage : Page
{
    public DashboardViewModel ViewModel { get; } = App.Services.GetRequiredService<DashboardViewModel>();

    public DashboardPage() => InitializeComponent();

    private async void Page_Loaded(object sender, RoutedEventArgs e) => await ViewModel.StartAsync(DispatcherQueue);

    private void Page_Unloaded(object sender, RoutedEventArgs e) => ViewModel.Stop();

    private void QuickOptimize_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateToOptimization("Balanced");
}
