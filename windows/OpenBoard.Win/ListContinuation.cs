using System.Text.RegularExpressions;

namespace OpenBoard_Win;

/// <summary>
/// What Enter does on a Markdown list or quote line, as in every Markdown editor: start the next item, carry
/// the marker onto the new line when splitting, or end the list when the item is empty.
/// </summary>
public static class ListContinuation
{
    /// <summary>Replace <see cref="Length"/> characters at <see cref="Start"/> with <see cref="Replacement"/>; the caret goes to the end of the replacement.</summary>
    public readonly record struct Edit(int Start, int Length, string Replacement);

    private static readonly Regex ListMarker = new(
        @"^(?<indent>[ \t]*)(?:(?<bullet>[-*+])|(?<number>\d{1,9})(?<delimiter>[.)]))[ \t]+(?<box>\[[ xX]\][ \t]+)?",
        RegexOptions.CultureInvariant);

    private static readonly Regex QuoteMarker = new(@"^[ \t]*(?:>[ \t]?)+", RegexOptions.CultureInvariant);

    /// <summary>
    /// The edit for pressing Enter with the caret at <paramref name="caret"/> (no selection), or null when Enter
    /// should just insert a line break: not a list line, or the caret is inside the marker itself.
    /// Line breaks in <paramref name="text"/> may be CR, LF or CRLF; the inserted one is CR, as the editor uses.
    /// </summary>
    public static Edit? OnEnter(string text, int caret)
    {
        if (caret < 0 || caret > text.Length)
        {
            return null;
        }

        var lineStart = caret == 0 ? 0 : text.LastIndexOfAny(['\r', '\n'], caret - 1) + 1;
        var lineEnd = text.IndexOfAny(['\r', '\n'], caret);
        if (lineEnd < 0)
        {
            lineEnd = text.Length;
        }

        var line = text[lineStart..lineEnd];
        string nextMarker;
        int markerLength;
        var list = ListMarker.Match(line);
        if (list.Success)
        {
            markerLength = list.Length;
            var box = list.Groups["box"].Success ? "[ ] " : string.Empty;
            string item;
            if (list.Groups["bullet"].Success)
            {
                item = list.Groups["bullet"].Value;
            }
            else
            {
                item = (int.Parse(list.Groups["number"].Value) + 1) + list.Groups["delimiter"].Value;
            }

            nextMarker = list.Groups["indent"].Value + item + " " + box;
        }
        else
        {
            var quote = QuoteMarker.Match(line);
            if (!quote.Success)
            {
                return null;
            }

            markerLength = quote.Length;
            nextMarker = quote.Value.EndsWith(' ') ? quote.Value : quote.Value + " ";
        }

        if (caret < lineStart + markerLength)
        {
            return null; // Enter inside the marker itself is just a line break
        }

        if (string.IsNullOrWhiteSpace(line[markerLength..]))
        {
            return new Edit(lineStart, lineEnd - lineStart, string.Empty); // an empty item ends the list
        }

        return new Edit(caret, 0, "\r" + nextMarker);
    }
}
