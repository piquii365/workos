using WorkOS.Core.Notes.Interfaces;

namespace WorkOS.Core.Notes.Logic;

public class NoteQueries(INoteRepository notes, INoteItemRepository items) : INoteQueries
{
    public async Task<(Note Note, List<NoteItem> Items)> GetWithItemsAsync(Guid noteId)
    {
        var note = await notes.GetAsync(noteId) is { IsDeleted: false } n ? n : throw new DomainException("That note no longer exists.");
        return (note, await items.GetForNoteAsync(noteId));
    }
}
