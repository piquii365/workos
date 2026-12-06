namespace WorkOS.Core.Notes.Interfaces;

/// <summary>Read-only queries for screens that need several entities at once.</summary>
public interface INoteQueries
{
    Task<(Note Note, List<NoteItem> Items)> GetWithItemsAsync(Guid noteId);
}
