using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Sync.Logic;

public enum SyncStatus { Idle, Syncing, Offline, SignedOut, Error }

public class SyncService(ISyncStore store, IApiGateway api, ITokenStore tokens, ICaptureRepository captures,
                         ReminderPlanner reminders, IClock clock) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    public SyncStatus Status { get; private set; }
    public DateTime? LastSuccess { get; private set; }
    public string? LastError { get; private set; }
    public event EventHandler? StatusChanged;

    /// <summary>
    /// Push, then upload audio, then pull. The order matters: the guide uploaded audio first, so the server
    /// answered 404 for a capture it hadn't received yet, and voice notes stayed stuck.
    /// </summary>
    public async Task SyncAsync(CancellationToken ct = default)
    {
        if (!await _gate.WaitAsync(0, ct)) return;          // one at a time; skip, don't queue
        try
        {
            if (string.IsNullOrEmpty(await tokens.GetAsync())) { Set(SyncStatus.SignedOut); return; }
            Set(SyncStatus.Syncing);

            var outgoing = await store.CollectPendingAsync();
            if (!outgoing.IsEmpty)
            {
                await api.PushAsync(outgoing, ct);
                await store.MarkPushedAsync(outgoing);
            }

            foreach (var c in await captures.GetPendingAudioAsync())
            {
                await api.UploadAudioAsync(c.Id, c.LocalAudioPath!, ct);
                c.AudioUploaded = true;                     // device-only: nothing to sync
                await captures.SaveLocalAsync(c);
            }

            var incoming = await api.PullAsync(await store.GetCursorAsync(), ct);
            await store.ApplyServerChangesAsync(incoming);
            await reminders.ReplanAllAsync();               // the server may have changed dates

            LastSuccess = clock.UtcNow;
            LastError = null;
            Set(SyncStatus.Idle);
        }
        catch (OfflineException) { Set(SyncStatus.Offline); }
        catch (ApiException ex) when (ex.IsUnauthorized) { Set(SyncStatus.SignedOut); }
        catch (Exception ex)
        {
            LastError = ex.Message;
            Set(SyncStatus.Error);
            throw;                                          // let the app log it
        }
        finally { _gate.Release(); }
    }

    private void Set(SyncStatus s)
    {
        Status = s;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _gate.Dispose();
        GC.SuppressFinalize(this);
    }
}
