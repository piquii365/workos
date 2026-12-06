using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Notes.Interfaces;

public interface INoteRepository : IRepository<Note>
{
    Task<List<Note>> SearchAsync(string text);
    Task<List<Note>> GetRecentAsync(int count);
}

public interface INoteItemRepository : IRepository<NoteItem>
{
    Task<List<NoteItem>> GetForNoteAsync(Guid noteId);
    Task<List<NoteItem>> GetOpenLoopsAsync();
    Task<List<NoteItem>> GetDueFollowUpsAsync(DateTime nowUtc);
}
