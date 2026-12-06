using WorkOS.Core.Notes.Logic;

namespace WorkOS.Core.Tests.Notes;

public class FollowUpPlannerTests
{
    private static DateTime Utc(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, DateTimeKind.Utc);

    private static (FollowUpPlanner Planner, FakeClock Clock) Make(DateTime nowUtc, string zone = "Africa/Harare")
    {
        var clock = new FakeClock(nowUtc, zone);
        return (new FollowUpPlanner(clock, new FollowUpSettings()), clock);
    }

    [Fact]
    public void Quick_note_follows_up_at_five_pm_local()
    {
        var (p, _) = Make(Utc(7, 8));                              // 10:00 Harare
        p.FirstFollowUp(new Note { Kind = NoteKind.Quick }).Should().Be(Utc(7, 15));   // 17:00 Harare
    }

    [Fact]
    public void Late_meeting_follows_up_two_hours_later()
    {
        var (p, _) = Make(Utc(7, 13));                             // 15:00 Harare
        p.FirstFollowUp(new Note { Kind = NoteKind.Meeting }).Should().Be(Utc(7, 15));  // max(17:00, 17:00)
        var (p2, _) = Make(Utc(7, 14));                            // 16:00 Harare
        p2.FirstFollowUp(new Note { Kind = NoteKind.Meeting }).Should().Be(Utc(7, 16)); // 18:00 Harare
    }

    [Fact]
    public void A_note_written_after_end_of_day_follows_up_next_morning()
    {
        var (p, _) = Make(Utc(7, 17));                             // 19:00 Harare
        p.FirstFollowUp(new Note { Kind = NoteKind.Quick }).Should().Be(Utc(8, 4));    // 06:00 Harare tomorrow
    }

    [Fact]
    public void Ladder_steps_then_stops()
    {
        var (p, _) = Make(Utc(7, 8));                              // Monday
        p.NextFollowUp(1).Should().Be(Utc(8, 4));                  // Tue 06:00 local
        p.NextFollowUp(2).Should().Be(Utc(9, 4));                  // Wed 06:00 local
        p.NextFollowUp(3).Should().Be(Utc(11, 12));                // Fri 14:00 local
        p.NextFollowUp(4).Should().BeNull();
    }

    [Fact]
    public void Nothing_is_sent_in_quiet_hours()
    {
        var (p, _) = Make(Utc(7, 21));                             // 23:00 Harare
        var note = new Note { Title = "N" };
        var item = new NoteItem { NoteId = note.Id, Text = "x", FollowUpAt = Utc(7, 15) };
        p.DueBatches([item], new Dictionary<Guid, Note> { [note.Id] = note }, 0).Should().BeEmpty();
    }

    [Fact]
    public void Daily_cap_limits_batches_and_items_are_grouped_by_note()
    {
        var (p, _) = Make(Utc(7, 10));
        var notes = Enumerable.Range(0, 5).Select(i => new Note { Title = $"N{i}" }).ToList();
        var items = notes.SelectMany(n => new[]
        {
            new NoteItem { NoteId = n.Id, Text = "a", FollowUpAt = Utc(7, 9) },
            new NoteItem { NoteId = n.Id, Text = "b", FollowUpAt = Utc(7, 9) }
        }).ToList();
        var map = notes.ToDictionary(n => n.Id);

        p.DueBatches(items, map, sentToday: 0).Should().HaveCount(3).And.OnlyContain(b => b.Items.Count == 2);
        p.DueBatches(items, map, sentToday: 2).Should().HaveCount(1);
        p.DueBatches(items, map, sentToday: 3).Should().BeEmpty();
    }

    [Fact]
    public void Batch_message_reads_naturally()
    {
        var note = new Note { Title = "Standup" };
        new FollowUpBatch(note, [new NoteItem { Text = "x" }]).Message.Should().Be("Still open from Standup: x");
        new FollowUpBatch(note, [new NoteItem(), new NoteItem()]).Message.Should().Be("2 items from Standup still need a decision");
    }

    [Fact]
    public void Local_times_follow_daylight_saving()
    {
        // London in July is UTC+1: 17:00 local is 16:00 UTC
        var clock = new FakeClock(new DateTime(2026, 7, 6, 9, 0, 0, DateTimeKind.Utc), "Europe/London");
        new FollowUpPlanner(clock, new FollowUpSettings()).FirstFollowUp(new Note())
            .Should().Be(new DateTime(2026, 7, 6, 16, 0, 0, DateTimeKind.Utc));
    }
}
