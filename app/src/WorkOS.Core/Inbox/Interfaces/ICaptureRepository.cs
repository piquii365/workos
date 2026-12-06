using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Inbox.Interfaces;

public interface ICaptureRepository : IRepository<Capture>
{
    Task<List<Capture>> GetInboxAsync();         // New, Uploaded, Processed
    Task<List<Capture>> GetPendingAudioAsync();

    /// <summary>Saves a device-only change (such as AudioUploaded) without queueing it for sync.</summary>
    Task SaveLocalAsync(Capture capture);
}
