using System.Text.Json;
using WorkOS.Core.Shared.Dto;

namespace WorkOS.Core.Inbox.Dto;

public static class CaptureMapper
{
    public static CaptureDto ToDto(this Capture c) =>
        new(c.Id, c.RawText, c.Status, c.SuggestionsJson, c.CreatedAt, c.UpdatedAt, c.DeletedAt);

    /// <summary>Server data onto an existing local row, keeping device-only fields.</summary>
    public static Capture ApplyTo(this CaptureDto d, Capture? local) => new()
    {
        Id = d.Id, RawText = d.RawText, Status = d.Status, SuggestionsJson = d.SuggestionsJson,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt,
        LocalAudioPath = local?.LocalAudioPath,
        AudioUploaded = local?.AudioUploaded ?? true     // a row first seen from the server has nothing to upload
    };

    /// <summary>Null when there are no suggestions yet or the stored JSON is unreadable.</summary>
    public static CaptureSuggestionsDto? ParseSuggestions(this Capture c)
    {
        if (string.IsNullOrWhiteSpace(c.SuggestionsJson)) return null;
        try { return JsonSerializer.Deserialize<CaptureSuggestionsDto>(c.SuggestionsJson, ContractJson.Api); }
        catch (JsonException) { return null; }
    }
}
