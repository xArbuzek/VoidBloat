using Microsoft.UI.Xaml;

namespace VoidBloat.App.Services;

/// <summary>Function-binding helpers for XAML (x:Bind local:Vis.Of(...)).</summary>
public static class Vis
{
    public static Visibility Of(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
