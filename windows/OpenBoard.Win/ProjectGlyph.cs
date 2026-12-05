using System.Text;

namespace OpenBoard_Win;

public static class ProjectGlyph
{
    private static readonly Dictionary<string, string> MacSymbols = new(StringComparer.Ordinal)
    {
        ["star.fill"] = "⭐", ["bookmark.fill"] = "🔖", ["heart.fill"] = "❤️",
        ["flag.fill"] = "🚩", ["bolt.fill"] = "⚡", ["bell.fill"] = "🔔",
        ["lightbulb.fill"] = "💡", ["folder.fill"] = "📁", ["calendar"] = "📅",
        ["envelope.fill"] = "✉️", ["doc.fill"] = "📄", ["book.fill"] = "📚",
        ["house.fill"] = "🏠", ["briefcase.fill"] = "💼", ["camera.fill"] = "📷",
        ["gamecontroller.fill"] = "🎮", ["chart.bar.fill"] = "📊", ["flame.fill"] = "🔥",
        ["tag.fill"] = "🏷️", ["key.fill"] = "🔑", ["lock.fill"] = "🔒", ["target"] = "🎯",
    };

    public static string Text(string icon)
    {
        if (string.IsNullOrEmpty(icon))
        {
            return "📁";
        }

        if (MacSymbols.TryGetValue(icon, out var equivalent)) return equivalent;

        if (icon.EnumerateRunes().Any(rune => System.Text.Rune.GetUnicodeCategory(rune) == System.Globalization.UnicodeCategory.OtherSymbol))
        {
            return icon;
        }

        return "◆";
    }
}
