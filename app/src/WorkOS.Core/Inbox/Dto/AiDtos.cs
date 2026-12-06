namespace WorkOS.Core.Inbox.Dto;

public record CaptureSuggestionsDto(List<SuggestedItemDto> Items);

public record SuggestedItemDto(
    string Kind,                 // "task" | "commitment" | "note_item" | "waiting_on"
    string? Title, string? Space, string? Project, DateTime? Due, int? EffortMinutes,
    string? Priority, string? Person, string? What, Guid? BlockedByTaskId, string? Reason);

public record ConfirmCaptureRequestDto(List<SuggestedItemDto> Items);

public record ExplainImpactResponseDto(string Summary, List<string> Options);
