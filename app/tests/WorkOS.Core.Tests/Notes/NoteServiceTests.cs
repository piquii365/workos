using NSubstitute;

namespace WorkOS.Core.Tests.Notes;

public sealed class NoteServiceTests : IAsyncLifetime
{
    private readonly Harness _h = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _h.DisposeAsync();

    [Fact]
    public async Task Finish_turns_marked_lines_into_items_once()
    {
        var note = await _h.NoteService.StartAsync(NoteKind.Meeting, "Standup");
        await _h.NoteService.SaveBodyAsync(note.Id, "[] send deck\n? budget owner\nnothing here");

        (await _h.NoteService.FinishAsync(note.Id)).Should().HaveCount(2);
        (await _h.NoteService.FinishAsync(note.Id)).Should().BeEmpty();     // idempotent
        (await _h.NoteService.GetOpenLoopsAsync()).Should().HaveCount(2);
        await _h.Scheduler.Received().ScheduleAsync($"note:{note.Id}", "Standup", Arg.Any<string>(), Arg.Any<DateTime>(), $"triage/{note.Id}");
    }

    [Fact]
    public async Task Deciding_every_item_triages_the_note_and_cancels_its_reminder()
    {
        var note = await _h.NoteService.StartAsync(NoteKind.Quick, "Ideas");
        await _h.NoteService.SaveBodyAsync(note.Id, "[] call bank\n@rudo will review");
        var items = await _h.NoteService.FinishAsync(note.Id);

        var task = await _h.NoteService.MakeTaskAsync(items[0].Id);
        _h.Scheduler.ClearReceivedCalls();
        var promise = await _h.NoteService.MakePromiseAsync(items[1].Id);

        task.SourceNoteItemId.Should().Be(items[0].Id);
        promise.Person.Should().Be("rudo");
        (await _h.NoteService.OpenAsync(note.Id)).Status.Should().Be(NoteStatus.Triaged);
        _h.Scheduler.Received().Cancel($"note:{note.Id}");
        await _h.Scheduler.DidNotReceive().ScheduleAsync($"note:{note.Id}", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Deciding_an_item_twice_is_refused()
    {
        var note = await _h.NoteService.StartAsync(NoteKind.Quick, "N");
        await _h.NoteService.SaveBodyAsync(note.Id, "[] a");
        var item = (await _h.NoteService.FinishAsync(note.Id)).Single();
        await _h.NoteService.FileAsync(item.Id);
        await FluentActions.Awaiting(() => _h.NoteService.DismissAsync(item.Id)).Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task An_existing_note_reopens_with_its_body()
    {
        var note = await _h.NoteService.StartAsync(NoteKind.Quick, "N");
        await _h.NoteService.SaveBodyAsync(note.Id, "hello");
        (await _h.NoteService.OpenAsync(note.Id)).Body.Should().Be("hello");
    }
}
