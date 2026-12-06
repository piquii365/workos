using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Notes.Dto;
using WorkOS.Core.Projects.Dto;
using WorkOS.Core.Promises.Dto;
using WorkOS.Core.Tasks.Dto;
using WorkOS.Core.Time.Dto;

namespace WorkOS.Core.Sync.Dto;

// Settable (not init) and never null: the source-generated reader would otherwise null out lists the
// server leaves out, and the server may send null for an empty list.
public record SyncBatchDto
{
    public List<SpaceDto> Spaces { get; set => field = value ?? []; } = [];
    public List<ProjectDto> Projects { get; set => field = value ?? []; } = [];
    public List<TaskDto> Tasks { get; set => field = value ?? []; } = [];
    public List<TaskLinkDto> TaskLinks { get; set => field = value ?? []; } = [];
    public List<TaskEventDto> TaskEvents { get; set => field = value ?? []; } = [];
    public List<CommitmentDto> Commitments { get; set => field = value ?? []; } = [];
    public List<CaptureDto> Captures { get; set => field = value ?? []; } = [];
    public List<NoteDto> Notes { get; set => field = value ?? []; } = [];
    public List<NoteItemDto> NoteItems { get; set => field = value ?? []; } = [];
    public List<TimeEntryDto> TimeEntries { get; set => field = value ?? []; } = [];

    public bool IsEmpty =>
        Spaces.Count + Projects.Count + Tasks.Count + TaskLinks.Count + TaskEvents.Count +
        Commitments.Count + Captures.Count + Notes.Count + NoteItems.Count + TimeEntries.Count == 0;
}

/// <summary>
/// What a pull returns. <see cref="Cursor"/> is a server-assigned change counter, never a clock:
/// the guide's "updated_at since last pull" misses edits that were made offline and pushed later,
/// because they carry the device's older timestamp.
/// </summary>
public record SyncPullResponseDto : SyncBatchDto
{
    public long Cursor { get; set; }
}
