using WorkOS.Core.Sync.Dto;

namespace WorkOS.Core.Sync.Interfaces;

/// <summary>Local change tracking, implemented over the outbox table in Data.</summary>
public interface ISyncStore
{
    Task<SyncBatchDto> CollectPendingAsync();                  // everything changed since the last push
    Task MarkPushedAsync(SyncBatchDto pushed);                 // clears only rows not edited since
    Task ApplyServerChangesAsync(SyncPullResponseDto pulled);  // a newer pending local edit wins
    Task<long?> GetCursorAsync();
    Task ResetAsync();                                         // on sign-out: forget the cursor
}
