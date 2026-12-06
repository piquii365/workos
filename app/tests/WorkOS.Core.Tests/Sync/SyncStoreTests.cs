using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Tasks.Dto;

namespace WorkOS.Core.Tests.Sync;

public sealed class SyncStoreTests : IAsyncLifetime
{
    private readonly Harness _h = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _h.DisposeAsync();
    private DateTime Now => _h.Clock.UtcNow;

    [Fact]
    public async Task Saving_writes_one_outbox_row_even_after_ten_saves()
    {
        var t = TaskItem.Create("A", Now);
        for (var i = 0; i < 10; i++) { t.Rename($"A{i}", Now.AddSeconds(i)); await _h.Tasks.SaveAsync(t); }
        (await _h.OutboxCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Stored_times_come_back_as_utc()
    {
        var t = TaskItem.Create("A", Now);
        t.DueAt = Now.AddDays(1);
        await _h.Tasks.SaveAsync(t);
        var back = (await _h.Tasks.GetAsync(t.Id))!;
        back.DueAt.Should().Be(Now.AddDays(1));
        back.DueAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        back.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Collect_then_mark_pushed_clears_the_outbox()
    {
        var t = TaskItem.Create("A", Now);
        await _h.Tasks.SaveAsync(t);
        var batch = await _h.SyncStore.CollectPendingAsync();
        batch.Tasks.Should().ContainSingle(x => x.Id == t.Id && x.Title == "A");

        await _h.SyncStore.MarkPushedAsync(batch);

        (await _h.OutboxCountAsync()).Should().Be(0);
        (await _h.SyncStore.CollectPendingAsync()).IsEmpty.Should().BeTrue();
    }

    [Fact]
    public async Task An_edit_made_during_the_push_is_not_cleared()
    {
        var t = TaskItem.Create("A", Now);
        await _h.Tasks.SaveAsync(t);
        var batch = await _h.SyncStore.CollectPendingAsync();

        t.Rename("A edited", Now.AddMinutes(1));
        await _h.Tasks.SaveAsync(t);
        await _h.SyncStore.MarkPushedAsync(batch);

        (await _h.SyncStore.CollectPendingAsync()).Tasks.Single().Title.Should().Be("A edited");
    }

    [Fact]
    public async Task A_pulled_row_does_not_overwrite_a_newer_pending_local_edit()
    {
        var t = TaskItem.Create("Local", Now.AddMinutes(5));
        await _h.Tasks.SaveAsync(t);
        var older = t.ToDto() with { Title = "Server", UpdatedAt = Now };

        await _h.SyncStore.ApplyServerChangesAsync(new SyncPullResponseDto { Cursor = 7, Tasks = [older] });

        (await _h.Tasks.GetAsync(t.Id))!.Title.Should().Be("Local");
        (await _h.SyncStore.GetCursorAsync()).Should().Be(7);
    }

    [Fact]
    public async Task A_newer_server_row_wins_and_clears_the_stale_outbox_entry()
    {
        var t = TaskItem.Create("Local", Now);
        await _h.Tasks.SaveAsync(t);
        var newer = t.ToDto() with { Title = "Server", UpdatedAt = Now.AddMinutes(5) };

        await _h.SyncStore.ApplyServerChangesAsync(new SyncPullResponseDto { Cursor = 1, Tasks = [newer] });

        (await _h.Tasks.GetAsync(t.Id))!.Title.Should().Be("Server");
        (await _h.OutboxCountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Pulled_rows_are_never_queued_to_push_back()
    {
        var dto = TaskItem.Create("From server", Now).ToDto();
        await _h.SyncStore.ApplyServerChangesAsync(new SyncPullResponseDto { Cursor = 1, Tasks = [dto] });
        (await _h.OutboxCountAsync()).Should().Be(0);
        (await _h.Tasks.GetAsync(dto.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task A_pulled_capture_keeps_its_local_audio_path()
    {
        var c = Capture.FromAudio("/voice/a.wav", Now);
        await _h.Captures.SaveAsync(c);
        await _h.SyncStore.MarkPushedAsync(await _h.SyncStore.CollectPendingAsync());

        var fromServer = c.ToDto() with { RawText = "transcribed", Status = CaptureStatus.Processed, UpdatedAt = Now.AddMinutes(1) };
        await _h.SyncStore.ApplyServerChangesAsync(new SyncPullResponseDto { Cursor = 2, Captures = [fromServer] });

        var local = (await _h.Captures.GetAsync(c.Id))!;
        local.LocalAudioPath.Should().Be("/voice/a.wav");
        local.RawText.Should().Be("transcribed");
    }

    [Fact]
    public async Task Marking_audio_uploaded_is_local_only()
    {
        var c = Capture.FromAudio("/voice/a.wav", Now);
        await _h.Captures.SaveAsync(c);
        await _h.SyncStore.MarkPushedAsync(await _h.SyncStore.CollectPendingAsync());

        c.AudioUploaded = true;
        await _h.Captures.SaveLocalAsync(c);

        (await _h.OutboxCountAsync()).Should().Be(0);
        (await _h.Captures.GetPendingAudioAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Reset_forgets_the_cursor()
    {
        await _h.SyncStore.ApplyServerChangesAsync(new SyncPullResponseDto { Cursor = 9 });
        await _h.SyncStore.ResetAsync();
        (await _h.SyncStore.GetCursorAsync()).Should().BeNull();
    }

    [Fact]
    public async Task Repository_queries_skip_deleted_and_filter_correctly()
    {
        var open = TaskItem.Create("open", Now); open.DueAt = Now.AddDays(1);
        var done = TaskItem.Create("done", Now); done.Complete(Now);
        var gone = TaskItem.Create("gone", Now); gone.Delete(Now);
        foreach (var t in new[] { open, done, gone }) await _h.Tasks.SaveAsync(t);

        (await _h.Tasks.GetOpenAsync()).Select(t => t.Title).Should().Equal("open");
        (await _h.Tasks.GetAllAsync()).Should().HaveCount(2);
        (await _h.Tasks.GetDueBetweenAsync(Now, Now.AddDays(2))).Select(t => t.Title).Should().Equal("open");

        var item = new NoteItem { NoteId = Guid.NewGuid(), Text = "x", FollowUpAt = Now.AddHours(-1) };
        item.Stamp(Now);
        await _h.NoteItems.SaveAsync(item);
        (await _h.NoteItems.GetDueFollowUpsAsync(Now)).Should().ContainSingle();
        (await _h.NoteItems.GetDueFollowUpsAsync(Now.AddHours(-2))).Should().BeEmpty();
    }
}
