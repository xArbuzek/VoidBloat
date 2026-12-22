using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class NetworkPage : Page
{
    public NetworkViewModel ViewModel { get; } = App.Services.GetRequiredService<NetworkViewModel>();

    public NetworkPage() => InitializeComponent();

    private void Page_Loaded(object sender, RoutedEventArgs e) => ViewModel.RefreshDiagnostics();
    private void Refresh_Click(object sender, RoutedEventArgs e) => ViewModel.RefreshDiagnostics();
    private async void FlushDns_Click(object sender, RoutedEventArgs e) => await ViewModel.FlushDnsAsync();
    private async void ResetNetwork_Click(object sender, RoutedEventArgs e) => await ViewModel.ResetNetworkAsync();
}