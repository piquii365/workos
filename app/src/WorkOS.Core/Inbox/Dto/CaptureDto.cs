namespace WorkOS.Core.Inbox.Dto;

public record CaptureDto(Guid Id, string? RawText, CaptureStatus Status, string? SuggestionsJson,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);   // no LocalAudioPath, on purpose
