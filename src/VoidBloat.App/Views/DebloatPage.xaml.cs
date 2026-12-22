using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VoidBloat.App.Services;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class DebloatPage : Page
{
    public DebloatViewModel ViewModel { get; } = App.Services.GetRequiredService<DebloatViewModel>();

    public DebloatPage() => InitializeComponent();

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.HasScanned) await ViewModel.ScanAsync();
    }

    private async void Rescan_Click(object sender, RoutedEventArgs e) => await ViewModel.ScanAsync();

    private void SelectSafe_Click(object sender, RoutedEventArgs e) => ViewModel.SelectSafe();

    private void Clear_Click(object sender, RoutedEventArgs e) => ViewModel.ClearSelection();

    private void Elevate_Click(object sender, RoutedEventArgs e) => ElevationHelper.RestartAsAdministrator();

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedApps().Count == 0)
        {
            ViewModel.StatusMessage = "Tick at least one app first.";
            return;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Remove these apps?",
            Content = new ScrollViewer
            {
                MaxHeight = 420,
                Content = new TextBlock { Text = ViewModel.BuildPreview(), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true },
            },
            PrimaryButtonText = "Remove",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary) await ViewModel.RemoveAsync();
    }
}
