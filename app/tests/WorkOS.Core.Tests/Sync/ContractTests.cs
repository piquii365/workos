using System.Text.Json;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Notes.Dto;
using WorkOS.Core.Projects.Dto;
using WorkOS.Core.Promises.Dto;
using WorkOS.Core.Shared.Dto;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Tasks.Dto;
using WorkOS.Core.Time.Dto;

namespace WorkOS.Core.Tests.Sync;

public class ContractTests
{
    private static readonly DateTime Now = Dates.Monday0600Utc;

    private static T Full<T>(T e) where T : Entity { e.Stamp(Now); e.Delete(Now.AddHours(1)); return e; }

    [Fact]
    public void Every_mapper_round_trips()
    {
        var task = Full(new TaskItem
        {
            SpaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(), ParentTaskId = Guid.NewGuid(), SourceNoteItemId = Guid.NewGuid(),
            Title = "T", Notes = "n", Status = TaskStatus.InProgress, Priority = Priority.High, EffortMinutes = 30,
            PlannedStart = Now, DueAt = Now, StartedAt = Now, DoneAt = Now, ExternalParty = "X"
        });
        task.ToDto().ToEntity().Should().BeEquivalentTo(task);

        var link = Full(new TaskLink { FromTaskId = Guid.NewGuid(), ToTaskId = Guid.NewGuid(), Type = LinkType.WaitingOn, LagDays = 2, ExpectedAt = Now });
        link.ToDto().ToEntity().Should().BeEquivalentTo(link);

        var ev = Full(TaskEvent.Record(Guid.NewGuid(), TaskEventKind.DueChanged, Now, "a", "b", "r", Guid.NewGuid()));
        ev.ToDto().ToEntity().Should().BeEquivalentTo(ev);

        var space = Full(new Space { Name = "S", ColorHex = "#000", SortOrder = 3 });
        space.ToDto().ToEntity().Should().BeEquivalentTo(space);

        var project = Full(new Project { SpaceId = Guid.NewGuid(), Name = "P", Deadline = Now, Status = ProjectStatus.OnHold });
        project.ToDto().ToEntity().Should().BeEquivalentTo(project);

        var c = Full(new Commitment { Person = "A", What = "W", DueAt = Now, Source = "s", Status = CommitmentStatus.Broken, RenegotiationNote = "n", TaskId = Guid.NewGuid() });
        c.ToDto().ToEntity().Should().BeEquivalentTo(c);

        var note = Full(new Note { SpaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(), Title = "T", Body = "B", Kind = NoteKind.Meeting, Status = NoteStatus.Triaged, MeetingWith = "M", MeetingAt = Now, CalendarEventId = "cal" });
        note.ToDto().ToEntity().Should().BeEquivalentTo(note);

        var item = Full(new NoteItem { NoteId = Guid.NewGuid(), Text = "t", Kind = NoteItemKind.Question, Status = NoteItemStatus.Answered, Person = "p", TaskId = Guid.NewGuid(), CommitmentId = Guid.NewGuid(), Answer = "a", FollowUpAt = Now, NudgeCount = 2, ResolvedAt = Now });
        item.ToDto().ToEntity().Should().BeEquivalentTo(item);

        var time = Full(new TimeEntry { TaskId = Guid.NewGuid(), StartedAt = Now, EndedAt = Now.AddHours(1), Source = TimeSource.Manual });
        time.ToDto().ToEntity().Should().BeEquivalentTo(time);

        var capture = Full(new Capture { RawText = "r", Status = CaptureStatus.Processed, SuggestionsJson = "{}" });
        capture.ToDto().ApplyTo(null).Should().BeEquivalentTo(capture, o => o.Excluding(x => x.AudioUploaded));
    }

    [Fact]
    public void ApplyTo_keeps_device_only_audio_fields()
    {
        var local = new Capture { LocalAudioPath = "/voice/a.wav", AudioUploaded = false };
        var merged = local.ToDto() with { RawText = "transcribed", Status = CaptureStatus.Processed };
        var result = merged.ApplyTo(local);
        result.LocalAudioPath.Should().Be("/voice/a.wav");
        result.AudioUploaded.Should().BeFalse();
        result.RawText.Should().Be("transcribed");
    }

    [Fact]
    public void Api_json_is_snake_case_with_utc_times()
    {
        var unspecified = DateTime.SpecifyKind(Now, DateTimeKind.Unspecified);   // what SQLite hands back
        var batch = new SyncBatchDto { Tasks = [new TaskItem { Title = "T", Status = TaskStatus.InProgress, DueAt = unspecified }.ToDto()] };

        var json = JsonSerializer.Serialize(batch, ContractJson.Api);

        json.Should().Contain("\"tasks\":[").And.Contain("\"status\":\"in_progress\"")
            .And.Contain("\"due_at\":\"2026-12-07T06:00:00Z\"").And.Contain("\"task_links\":[]")
            .And.NotContain("\"notes\":null");
    }

    [Fact]
    public void Pull_response_reads_the_cursor_and_converts_offsets_to_utc()
    {
        const string json = """{"cursor":42,"tasks":[{"id":"6f9619ff-8b86-d011-b42d-00c04fc964ff","title":"T","status":"waiting","priority":"urgent","created_at":"2026-12-07T08:00:00+02:00","updated_at":"2026-12-07T06:00:00Z"}]}""";
        var pulled = JsonSerializer.Deserialize<SyncPullResponseDto>(json, ContractJson.Api)!;

        pulled.Cursor.Should().Be(42);
        var t = pulled.Tasks.Single();
        t.Status.Should().Be(TaskStatus.Waiting);
        t.Priority.Should().Be(Priority.Urgent);
        t.CreatedAt.Should().Be(Now);
        t.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        pulled.Notes.Should().BeEmpty();
    }

    [Fact]
    public void Bad_suggestions_json_reads_as_none() =>
        new Capture { SuggestionsJson = "{not json" }.ParseSuggestions().Should().BeNull();

    [Fact]
    public void Suggestions_parse()
    {
        var c = new Capture { SuggestionsJson = """{"items":[{"kind":"task","title":"Call bank","due":"2026-12-08T07:00:00Z","effort_minutes":15}]}""" };
        var s = c.ParseSuggestions()!.Items.Single();
        s.Title.Should().Be("Call bank");
        s.EffortMinutes.Should().Be(15);
    }
}
