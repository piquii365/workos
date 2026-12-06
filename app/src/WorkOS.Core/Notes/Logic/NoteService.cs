using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Promises.Logic;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Tasks.Logic;

namespace WorkOS.Core.Notes.Logic;

public class NoteService(
    INoteRepository notes,
    INoteItemRepository items,
    TaskService taskService,
    CommitmentService commitments,
    FollowUpPlanner planner,
    ReminderPlanner reminders,
    IClock clock)
{
    public async Task<Note> StartAsync(NoteKind kind, string title, string? meetingWith = null, Guid? projectId = null)
    {
        var note = Note.Start(kind, title, clock.UtcNow, meetingWith, projectId);
        await notes.SaveAsync(note);
        return note;
    }

    public async Task<Note> OpenAsync(Guid id) =>
        await notes.GetAsync(id) is { IsDeleted: false } n ? n : throw new DomainException("That note no longer exists.");

    public Task<List<Note>> GetRecentAsync(int count = 50) => notes.GetRecentAsync(count);
    public Task<List<Note>> SearchAsync(string text) => notes.SearchAsync(text);

    /// <summary>Autosave while typing: body only, no item parsing yet.</summary>
    public async Task SaveBodyAsync(Guid noteId, string body)
    {
        var note = await OpenAsync(noteId);
        if (note.Body == body) return;
        note.Edit(body, clock.UtcNow);
        await notes.SaveAsync(note);
    }

    public async Task RetitleAsync(Guid noteId, string title)
    {
        var note = await OpenAsync(noteId);
        note.Retitle(title, clock.UtcNow);
        await notes.SaveAsync(note);
    }

    /// <summary>"End meeting" or leaving the editor: turn marked lines into items. Safe to call more than once.</summary>
    public async Task<List<NoteItem>> FinishAsync(Guid noteId)
    {
        var note = await OpenAsync(noteId);
        var existing = (await items.GetForNoteAsync(note.Id)).Select(i => i.Text).ToHashSet(StringComparer.Ordinal);
        var firstFollowUp = planner.FirstFollowUp(note);
        var created = new List<NoteItem>();

        foreach (var parsed in NoteMarkup.Parse(note.Body).Where(p => existing.Add(p.Text)))
        {
            var item = new NoteItem
            {
                NoteId = note.Id, Text = parsed.Text, Kind = parsed.Kind,
                Person = parsed.Person, FollowUpAt = firstFollowUp
            };
            item.Stamp(clock.UtcNow);
            await items.SaveAsync(item);
            created.Add(item);
        }

        if (created.Count > 0 && note.Status == NoteStatus.Triaged)
        {
            note.Status = NoteStatus.Open;          // new undecided items: it isn't triaged any more
            note.Stamp(clock.UtcNow);
            await notes.SaveAsync(note);
        }

        await reminders.PlanForNoteAsync(note);
        return created;
    }

    public async Task<TaskItem> MakeTaskAsync(Guid itemId, DateTime? due = null)
    {
        var (item, note) = await RequireOpenItem(itemId);
        var task = await taskService.CreateAsync(item.Text, note.ProjectId, due, sourceNoteItemId: item.Id);
        item.ResolveAsTask(task.Id, clock.UtcNow);
        await AfterResolveAsync(item, note);
        return task;
    }

    public async Task<Commitment> MakePromiseAsync(Guid itemId, DateTime? due = null)
    {
        var (item, note) = await RequireOpenItem(itemId);
        var c = await commitments.CreateAsync(item.Person ?? note.MeetingWith ?? "", item.Text, due, source: note.Title);
        item.ResolveAsPromise(c.Id, clock.UtcNow);
        await AfterResolveAsync(item, note);
        return c;
    }

    public async Task FileAsync(Guid itemId)
    {
        var (item, note) = await RequireOpenItem(itemId);
        item.File(clock.UtcNow);
        await AfterResolveAsync(item, note);
    }

    public async Task DismissAsync(Guid itemId)
    {
        var (item, note) = await RequireOpenItem(itemId);
        item.Dismiss(clock.UtcNow);
        await AfterResolveAsync(item, note);
    }

    public async Task AnswerAsync(Guid itemId, string answer)
    {
        var (item, note) = await RequireOpenItem(itemId);
        item.AnswerWith(answer, clock.UtcNow);
        await AfterResolveAsync(item, note);
    }

    public Task<List<NoteItem>> GetOpenLoopsAsync() => items.GetOpenLoopsAsync();

    private async Task<(NoteItem Item, Note Note)> RequireOpenItem(Guid itemId)
    {
        var item = await items.GetAsync(itemId);
        if (item is not { IsOpenLoop: true }) throw new DomainException("This item already has a decision.");
        return (item, await OpenAsync(item.NoteId));
    }

    private async Task AfterResolveAsync(NoteItem item, Note note)
    {
        await items.SaveAsync(item);

        if ((await items.GetForNoteAsync(note.Id)).All(i => !i.IsOpenLoop))
        {
            note.MarkTriaged(clock.UtcNow);
            await notes.SaveAsync(note);
        }
        await reminders.PlanForNoteAsync(note);     // moves or cancels the note's reminder
    }
}
