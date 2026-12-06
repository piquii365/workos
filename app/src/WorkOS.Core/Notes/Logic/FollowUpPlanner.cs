using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Notes.Logic;

public class FollowUpSettings
{
    public TimeSpan EndOfDay { get; init; } = new(17, 0, 0);
    public TimeSpan Morning { get; init; } = new(6, 0, 0);
    public TimeSpan WeeklyReview { get; init; } = new(14, 0, 0);   // Fridays
    public TimeSpan QuietStart { get; init; } = new(22, 0, 0);
    public TimeSpan QuietEnd { get; init; } = new(6, 30, 0);
    public int MaxPerDay { get; init; } = 3;
}

public record FollowUpBatch(Note Note, List<NoteItem> Items)
{
    public string Message => Items.Count == 1
        ? $"Still open from {Note.Title}: {Items[0].Text}"
        : $"{Items.Count} items from {Note.Title} still need a decision";
}

/// <summary>
/// When to nudge you about undecided note items. Works in local time through <see cref="IClock.LocalZone"/>,
/// so "17:00" means 17:00 where you are, daylight saving included. The server's PHP copy must pass the same tests.
/// </summary>
public class FollowUpPlanner(IClock clock, FollowUpSettings s)
{
    public DateTime FirstFollowUp(Note note)
    {
        var now = clock.UtcNow;
        var endOfDay = clock.LocalToUtc(clock.LocalToday(), s.EndOfDay);
        var first = note.Kind == NoteKind.Meeting ? Later(now.AddHours(2), endOfDay) : endOfDay;
        // Written after end of day: tomorrow morning instead of a time that's already gone
        return first <= now ? clock.LocalToUtc(clock.LocalToday().AddDays(1), s.Morning) : first;
    }

    /// <summary>
    /// The ladder, by how many nudges will have been sent once this one goes out:
    /// 1 → next morning, 2 → the day after, 3 → Friday review, then stop pushing.
    /// (The guide passed the item before counting this nudge, so the ladder stopped after the first one.)
    /// </summary>
    public DateTime? NextFollowUp(int nudgesSent) => nudgesSent switch
    {
        1 => clock.LocalToUtc(clock.LocalToday().AddDays(1), s.Morning),
        2 => clock.LocalToUtc(clock.LocalToday().AddDays(2), s.Morning),
        3 => clock.LocalToUtc(NextFriday(), s.WeeklyReview),
        _ => null
    };

    public IEnumerable<FollowUpBatch> DueBatches(IEnumerable<NoteItem> open, IReadOnlyDictionary<Guid, Note> notes, int sentToday)
    {
        if (IsQuiet() || sentToday >= s.MaxPerDay) return [];
        var now = clock.UtcNow;
        return open.Where(i => i.IsOpenLoop && i.FollowUpAt <= now && notes.ContainsKey(i.NoteId))
                   .GroupBy(i => i.NoteId)
                   .OrderBy(g => g.Min(i => i.CreatedAt))
                   .Take(s.MaxPerDay - sentToday)
                   .Select(g => new FollowUpBatch(notes[g.Key], g.OrderBy(i => i.CreatedAt).ToList()))
                   .ToList();
    }

    public bool IsQuiet()
    {
        var t = clock.LocalNow().TimeOfDay;
        return s.QuietStart > s.QuietEnd
            ? t >= s.QuietStart || t < s.QuietEnd       // quiet hours span midnight
            : t >= s.QuietStart && t < s.QuietEnd;
    }

    private DateTime NextFriday()
    {
        var today = clock.LocalToday();
        var days = ((int)DayOfWeek.Friday - (int)today.DayOfWeek + 7) % 7;
        return today.AddDays(days == 0 ? 7 : days);
    }

    private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;
}
