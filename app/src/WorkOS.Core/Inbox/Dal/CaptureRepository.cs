using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Shared.Dal;

namespace WorkOS.Core.Inbox.Dal;

public class CaptureRepository(AppDatabase db) : Repository<Capture>(db), ICaptureRepository
{
    public async Task<List<Capture>> GetInboxAsync() =>
        Utc(await (await Db).Table<Capture>()
            .Where(c => c.DeletedAt == null &&
                        (c.Status == CaptureStatus.New || c.Status == CaptureStatus.Uploaded || c.Status == CaptureStatus.Processed))
            .OrderByDescending(c => c.CreatedAt).ToListAsync());

    public async Task<List<Capture>> GetPendingAudioAsync() =>
        Utc(await (await Db).Table<Capture>()
            .Where(c => c.DeletedAt == null && c.LocalAudioPath != null && !c.AudioUploaded).ToListAsync());

    public async Task SaveLocalAsync(Capture capture) => await (await Db).InsertOrReplaceAsync(capture);
}
