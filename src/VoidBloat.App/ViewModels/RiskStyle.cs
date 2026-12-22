using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.App.ViewModels;

/// <summary>Shared colours and labels for risk badges.</summary>
public static class RiskStyle
{
    private static readonly Brush SafeBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 46, 159, 91));
    private static readonly Brush ModerateBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 217, 142, 4));
    private static readonly Brush AdvancedBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 209, 52, 56));

    public static string Text(RiskLevel risk) => risk switch
    {
        RiskLevel.Safe => "Safe",
        RiskLevel.Moderate => "Moderate",
        _ => "Advanced",
    };

    public static Brush Brush(RiskLevel risk) => risk switch
    {
        RiskLevel.Safe => SafeBrush,
        RiskLevel.Moderate => ModerateBrush,
        _ => AdvancedBrush,
    };
}
