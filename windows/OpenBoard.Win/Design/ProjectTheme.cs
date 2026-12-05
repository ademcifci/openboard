using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using OpenBoard.Core;
using Windows.UI;

namespace OpenBoard_Win.Design;

/// <summary>Project color tokens and sidebar gradients (same tokens as the macOS app).</summary>
public static class ProjectTheme
{
    private static readonly Dictionary<string, Color> TokenColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["indigo"] = Color.FromArgb(255, 99, 102, 241),
        ["blue"] = Color.FromArgb(255, 59, 130, 246),
        ["teal"] = Color.FromArgb(255, 20, 184, 166),
        ["green"] = Color.FromArgb(255, 34, 197, 94),
        ["yellow"] = Color.FromArgb(255, 234, 179, 8),
        ["orange"] = Color.FromArgb(255, 249, 115, 22),
        ["red"] = Color.FromArgb(255, 239, 68, 68),
        ["pink"] = Color.FromArgb(255, 236, 72, 153),
        ["purple"] = Color.FromArgb(255, 168, 85, 247),
        ["gray"] = Color.FromArgb(255, 107, 114, 128),
    };

    public static Color TokenColor(string? token) =>
        token is not null && TokenColors.TryGetValue(token, out var color) ? color : TokenColors["indigo"];

    public static Color ParseHex(string hex)
    {
        if (string.IsNullOrEmpty(hex))
        {
            return TokenColors["indigo"];
        }

        var text = hex.TrimStart('#');
        if (text.Length is not (6 or 8))
        {
            return TokenColors["indigo"];
        }

        try
        {
            var argb = text.Length == 8
                ? Convert.ToUInt32(text, 16)
                : 0xFF000000u | Convert.ToUInt32(text, 16);
            return Color.FromArgb(
                (byte)((argb >> 24) & 0xFF),
                (byte)((argb >> 16) & 0xFF),
                (byte)((argb >> 8) & 0xFF),
                (byte)(argb & 0xFF));
        }
        catch
        {
            return TokenColors["indigo"];
        }
    }

    public static IReadOnlyList<Color> ResolveGradientColors(ProjectSummary? project)
    {
        if (project?.ThemeColors is { Count: >= 2 })
        {
            return project.ThemeColors.Select(ParseHex).Take(3).ToList();
        }

        var primary = TokenColor(project?.Color);
        var secondary = Blend(primary, TokenColor("purple"), 0.35);
        var tertiary = Blend(primary, TokenColor("pink"), 0.25);
        return [primary, secondary, tertiary];
    }

    public static LinearGradientBrush SidebarBrush(ProjectSummary? project, bool darkChrome)
    {
        var colors = ResolveGradientColors(project);
        var intensity = project?.ThemeIntensity ?? 50;
        var alpha = 0.55 + intensity / 200.0;
        var stops = new GradientStopCollection();
        for (var i = 0; i < colors.Count; i++)
        {
            var stopColor = colors[i];
            var a = (byte)Math.Clamp((int)(alpha * 255), 120, 235);
            stops.Add(new GradientStop
            {
                Color = Color.FromArgb(a, stopColor.R, stopColor.G, stopColor.B),
                Offset = colors.Count == 1 ? 0 : i / (double)(colors.Count - 1),
            });
        }

        if (darkChrome)
        {
            stops.Add(new GradientStop { Color = Color.FromArgb(240, 11, 16, 48), Offset = 1 });
        }

        return new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1),
            GradientStops = stops,
        };
    }

    public static SolidColorBrush ContentWash(ProjectSummary? project)
    {
        var colors = ResolveGradientColors(project);
        var c = colors[0];
        return new SolidColorBrush(Color.FromArgb(18, c.R, c.G, c.B));
    }

    public static LinearGradientBrush ProjectDotBrush(ProjectSummary project)
    {
        var colors = ResolveGradientColors(project);
        var stops = new GradientStopCollection();
        if (colors.Count == 1)
        {
            stops.Add(new GradientStop { Color = colors[0], Offset = 0 });
            stops.Add(new GradientStop { Color = colors[0], Offset = 1 });
        }
        else
        {
            stops.Add(new GradientStop { Color = colors[0], Offset = 0 });
            stops.Add(new GradientStop { Color = colors[Math.Min(1, colors.Count - 1)], Offset = 1 });
        }

        return new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1),
            GradientStops = stops,
        };
    }

    private static Color Blend(Color a, Color b, double t) =>
        Color.FromArgb(
            255,
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
}