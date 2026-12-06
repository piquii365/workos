namespace WorkOS.Core.Inbox.Entities;

/// <summary>A quick text or voice capture waiting in the Inbox.</summary>
public class Capture : Entity
{
    public string? RawText { get; set; }
    public string? LocalAudioPath { get; set; }        // device-only: the DTO doesn't have it
    public bool AudioUploaded { get; set; }
    public CaptureStatus Status { get; set; } = CaptureStatus.New;
    public string? SuggestionsJson { get; set; }       // AI output, parsed in Contracts

    public bool NeedsAudioUpload => LocalAudioPath is not null && !AudioUploaded && !IsDeleted;
    public bool IsInInbox => !IsDeleted && Status is CaptureStatus.New or CaptureStatus.Uploaded or CaptureStatus.Processed;

    public static Capture FromText(string text, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new DomainException("There's nothing to capture.");
        var c = new Capture { RawText = text.Trim() };
        c.Stamp(now);
        return c;
    }

    public static Capture FromAudio(string localPath, DateTime now)
    {
        var c = new Capture { LocalAudioPath = localPath, AudioUploaded = false };
        c.Stamp(now);
        return c;
    }

    public void MarkAudioUploaded(DateTime now) { AudioUploaded = true; Stamp(now); }
    public void Confirm(DateTime now) { Status = CaptureStatus.Confirmed; Stamp(now); }
    public void Discard(DateTime now) { Status = CaptureStatus.Discarded; Stamp(now); }
}
