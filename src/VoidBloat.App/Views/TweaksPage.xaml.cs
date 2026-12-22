using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using VoidBloat.App.Services;
using VoidBloat.App.ViewModels;

namespace VoidBloat.App.Views;

public sealed partial class TweaksPage : Page
{
    public TweaksViewModel ViewModel { get; } = App.Services.GetRequiredService<TweaksViewModel>();

    public TweaksPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is string profile) ViewModel.SelectedProfile = profile;
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedTweaks().Count == 0)
        {
            ViewModel.StatusMessage = "Select at least one tweak (or choose a profile) first.";
            return;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Review changes",
            Content = new ScrollViewer
            {
                MaxHeight = 420,
                Content = new TextBlock
                {
                    Text = ViewModel.BuildPreview(),
                    TextWrapping = TextWrapping.Wrap,
                    IsTextSelectionEnabled = true,
                    FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas"),
                    FontSize = 12,
                },
            },
            PrimaryButtonText = "Apply",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary) await ViewModel.ApplyAsync();
    }

    private async void Undo_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Undo last apply",
            Content = ViewModel.DescribeLastSession(),
            PrimaryButtonText = "Undo",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary) await ViewModel.UndoLastAsync();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e) => ViewModel.ClearSelection();

    private void Elevate_Click(object sender, RoutedEventArgs e) => ElevationHelper.RestartAsAdministrator();
}
