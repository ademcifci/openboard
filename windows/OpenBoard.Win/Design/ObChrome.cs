using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using OpenBoard.Core;
using Windows.UI;

namespace OpenBoard_Win.Design;

public static class ObChrome
{
    public static bool ResolveDarkSidebar(ProjectSummary? project, ElementTheme windowTheme) =>
        ObTheme.IsDark(ObTheme.ResolveWindowTheme(windowTheme));

    public static void ApplyWindowShell(
        ElementTheme theme,
        ProjectSummary? project,
        UIElement sidebarRoot,
        Panel? pageFrameHost,
        Border pageCard,
        Rectangle? sidebarGradientFill,
        Rectangle? sidebarGrain = null,
        Grid? windowRoot = null,
        bool refreshPageTextBrushes = true)
    {
        var resolved = ObTheme.ResolveWindowTheme(theme);
        var pageTheme = ObTheme.PageChromeTheme(project, theme);
        var darkSidebar = ResolveDarkSidebar(project, theme);
        if (sidebarGradientFill is not null)
        {
            sidebarGradientFill.Fill = SidebarBackground(project, theme);
        }

        var shell = ObTheme.Brush(ObTheme.ShellBase(pageTheme));
        if (windowRoot is not null)
        {
            windowRoot.Background = shell;
        }

        pageCard.Background = shell;
        pageCard.BorderBrush = ObTheme.Brush(ObTheme.CardStroke(pageTheme));
        pageCard.BorderThickness = new Thickness(1);

        if (pageFrameHost is not null)
        {
            pageFrameHost.Background = shell;
        }

        if (refreshPageTextBrushes)
        {
            ApplyPageResources(pageTheme, darkSidebar);
        }

        SetBrush("SidebarPrimaryBrush", ObTheme.SidebarTextPrimary(darkSidebar));
        SetBrush("SidebarSecondaryBrush", ObTheme.SidebarTextSecondary(darkSidebar));
        SetBrush("SidebarSelectionBrush", ObTheme.SidebarGlassFill(darkSidebar, selected: true));
        SetBrush("SidebarStrokeBrush", ObTheme.SidebarGlassStroke(darkSidebar));
        SetBrush("SidebarHoverBrush", ObTheme.SidebarGlassFillHover(darkSidebar));
        SetBrush("SidebarPressedBrush", ObTheme.SidebarGlassFillPressed(darkSidebar));

        if (sidebarGrain is not null)
        {
            sidebarGrain.Opacity = (project?.ThemeGrain ?? 20) / 100.0 * 0.35;
        }
    }

    public static void ApplyTaskPanelChrome(Border panel, ProjectSummary? project, ElementTheme windowTheme)
    {
        var pageTheme = ObTheme.PageChromeTheme(project, windowTheme);
        panel.Background = ObTheme.Brush(ObTheme.ShellBase(pageTheme));
        panel.BorderBrush = ObTheme.Brush(ObTheme.CardStroke(pageTheme));
        panel.BorderThickness = new Thickness(1);
        panel.CornerRadius = new CornerRadius(12);
    }

    public static void ApplyPageResources(ElementTheme theme, bool darkSidebar = false)
    {
        var dark = ObTheme.IsDark(theme);
        SetBrush("OpenBoardPageTextBrush", ObTheme.PageText(theme));
        SetBrush("OpenBoardMutedBrush", ObTheme.MutedText(theme));
        SetBrush("OpenBoardDividerBrush", ObTheme.Divider(theme));
        SetBrush("OpenBoardComposerBrush", ObTheme.FieldFill(theme));
        SetBrush(
            "OpenBoardInspectorBrush",
            dark ? Color.FromArgb(28, 255, 255, 255) : Color.FromArgb(38, 255, 255, 255));
        SetBrush("OpenBoardCardSurfaceBrush", ObTheme.ShellBase(theme));
        SetBrush("OpenBoardCardBorderBrush", ObTheme.CardStroke(theme));
        SetBrush("OpenBoardControlHoverBrush", ObTheme.ControlHover(theme));
        SetBrush("OpenBoardControlPressedBrush", ObTheme.ControlPressed(theme));
        SetBrush("OpenBoardErrorBrush", Color.FromArgb(255, 196, 43, 28));
        if (!darkSidebar)
        {
            SetBrush("SidebarHoverBrush", ObTheme.SidebarGlassFillHover(false));
        }
    }

    private static void SetBrush(string key, Color color)
    {
        if (Application.Current.Resources.TryGetValue(key, out var value)
            && value is SolidColorBrush brush)
        {
            brush.Color = color;
            return;
        }

        Application.Current.Resources[key] = ObTheme.Brush(color);
    }

    public static LinearGradientBrush SidebarBackground(ProjectSummary? project, ElementTheme windowTheme)
    {
        var pageTheme = ObTheme.PageChromeTheme(project, windowTheme);
        var anchor = ObTheme.ShellBase(pageTheme);

        if (project is null)
        {
            return SubtleShellGradient(anchor, ObTheme.IsDark(pageTheme));
        }

        var colors = ProjectTheme.ResolveGradientColors(project);
        var intensity = project.ThemeIntensity;
        var mix = Math.Clamp(intensity / 100.0, 0.2, 0.85);
        var stops = new GradientStopCollection();
        for (var i = 0; i < colors.Count; i++)
        {
            var c = colors[i];
            var wash = Blend(anchor, c, mix * 0.38);
            stops.Add(new GradientStop
            {
                Color = Color.FromArgb(255, wash.R, wash.G, wash.B),
                Offset = colors.Count == 1 ? 0 : i / (double)(colors.Count - 1),
            });
        }

        return new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1.15),
            GradientStops = stops,
        };
    }

    private static LinearGradientBrush SubtleShellGradient(Color anchor, bool dark)
    {
        var lift = Blend(anchor, Color.FromArgb(255, 255, 255, 255), dark ? 0.06 : 0.04);
        var dip = Blend(anchor, Color.FromArgb(255, 0, 0, 0), dark ? 0.05 : 0.03);
        return new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1.1),
            GradientStops =
            {
                new GradientStop { Color = lift, Offset = 0 },
                new GradientStop { Color = anchor, Offset = 0.55 },
                new GradientStop { Color = dip, Offset = 1 },
            },
        };
    }

    private static Color Blend(Color a, Color b, double t) =>
        Color.FromArgb(
            255,
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
}