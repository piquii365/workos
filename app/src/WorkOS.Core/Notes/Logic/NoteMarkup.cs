using System.Text.RegularExpressions;

namespace WorkOS.Core.Notes.Logic;

/// <summary>
/// Turns marked lines in a note into items. Pure parsing, no I/O.
/// <code>
/// [] send the deck          → Action
/// ? who owns the budget     → Question
/// ! we ship on Friday       → Decision
/// @tendai will send figures → Promise (any unmarked line that mentions someone)
/// </code>
/// </summary>
public static partial class NoteMarkup
{
    public record ParsedItem(string Text, NoteItemKind Kind, string? Person);

    // A mention starts a word, so "me@example.com" isn't one
    [GeneratedRegex(@"(?<![\w.])@(\w+)")]
    private static partial Regex Mention();

    public static IEnumerable<ParsedItem> Parse(string? body)
    {
        if (string.IsNullOrEmpty(body)) yield break;

        foreach (var raw in body.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var person = Mention().Match(line) is { Success: true } m ? m.Groups[1].Value : null;

            (NoteItemKind? kind, string text) = line switch
            {
                _ when line.StartsWith("[] ", StringComparison.Ordinal) => (NoteItemKind.Action, line[3..]),
                _ when line.StartsWith("[ ] ", StringComparison.Ordinal) => (NoteItemKind.Action, line[4..]),
                _ when line.StartsWith("? ", StringComparison.Ordinal) => (NoteItemKind.Question, line[2..]),
                _ when line.StartsWith("! ", StringComparison.Ordinal) => (NoteItemKind.Decision, line[2..]),
                _ when person is not null => (NoteItemKind.Promise, line),
                _ => ((NoteItemKind?)null, "")
            };

            if (kind is { } k && !string.IsNullOrWhiteSpace(text))
                yield return new ParsedItem(text.Trim(), k, person);
        }
    }
}
