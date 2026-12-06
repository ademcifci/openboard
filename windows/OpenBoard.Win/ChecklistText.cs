using System.Text.RegularExpressions;

namespace OpenBoard_Win;

/// <summary>Flips a Markdown checklist box in the note text when its check box is clicked in the preview.</summary>
public static class ChecklistText
{
    private static readonly Regex Box = new(@"^(\s*(?:[-*+]|\d+[.)])\s+\[)([ xX])(\].*)$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The note with the box on line <paramref name="lineIndex"/> flipped, or null if that line is not a checklist item.
    /// Lines are counted the way the preview counts them (CRLF, CR and LF each end a line).
    /// </summary>
    public static string? Toggle(string markdown, int lineIndex)
    {
        var separator = markdown.Contains("\r\n") ? "\r\n" : markdown.Contains('\r') ? "\r" : "\n";
        var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if (lineIndex < 0 || lineIndex >= lines.Length)
        {
            return null;
        }

        var match = Box.Match(lines[lineIndex]);
        if (!match.Success)
        {
            return null;
        }

        lines[lineIndex] = match.Groups[1].Value + (match.Groups[2].Value == " " ? "x" : " ") + match.Groups[3].Value;
        return string.Join(separator, lines);
    }
}
