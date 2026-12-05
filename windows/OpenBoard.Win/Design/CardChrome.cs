using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace OpenBoard_Win.Design;

public static class CardChrome
{
    /// <summary>Subtle card lift without ThemeShadow (safe on many task cards).</summary>
    public static void ApplyCardDepth(Border border, bool lifted = true)
    {
        border.Shadow = null;
        border.Translation = lifted
            ? new System.Numerics.Vector3(0, -1, 3)
            : new System.Numerics.Vector3(0, 0, 1);
    }

    /// <summary>One elevated page card (ThemeShadow receivers are easy to misconfigure and crash WinUI).</summary>
    public static void ApplyPageElevation(Border border, UIElement? _ = null)
    {
        border.Shadow = null;
        border.Translation = new System.Numerics.Vector3(0, 0, 8);
    }
}