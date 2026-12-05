namespace OpenBoard_Win;

public static class ProjectGlyph
{
    public static string Text(string icon)
    {
        if (string.IsNullOrEmpty(icon))
        {
            return "📁";
        }

        if (icon.Length <= 4 && icon.Any(ch => char.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.OtherSymbol))
        {
            return icon;
        }

        return "◆";
    }
}