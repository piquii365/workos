using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Shared.Dal;

namespace WorkOS.Core.Notes.Dal;

public class NoteRepository(AppDatabase db) : Repository<Note>(db), INoteRepository
{
    public async Task<List<Note>> SearchAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return await GetRecentAsync(50);
        var t = text.Trim();
        return Utc(await (await Db).Table<Note>()
            .Where(n => n.DeletedAt == null && (n.Title.Contains(t) || n.Body.Contains(t)))
            .OrderByDescending(n => n.UpdatedAt).Take(100).ToListAsync());
    }

    public async Task<List<Note>> GetRecentAsync(int count) =>
        Utc(await (await Db).Table<Note>().Where(n => n.DeletedAt == null)
            .OrderByDescending(n => n.UpdatedAt).Take(count).ToListAsync());
}

public class NoteItemRepository(AppDatabase db) : Repository<NoteItem>(db), INoteItemRepository
{
    public async Task<List<NoteItem>> GetForNoteAsync(Guid noteId) =>
        Utc(await (await Db).Table<NoteItem>().Where(i => i.DeletedAt == null && i.NoteId == noteId)
            .OrderBy(i => i.CreatedAt).ToListAsync());

    public async Task<List<NoteItem>> GetOpenLoopsAsync() =>
        Utc(await (await Db).Table<NoteItem>()
            .Where(i => i.DeletedAt == null && i.Status == NoteItemStatus.Open)
            .OrderBy(i => i.CreatedAt).ToListAsync());

    public async Task<List<NoteItem>> GetDueFollowUpsAsync(DateTime nowUtc) =>
        Utc(await (await Db).Table<NoteItem>()
            .Where(i => i.DeletedAt == null && i.Status == NoteItemStatus.Open && i.FollowUpAt != null && i.FollowUpAt <= nowUtc)
            .ToListAsync());
}
