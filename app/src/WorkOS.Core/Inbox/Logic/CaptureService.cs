using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Inbox.Logic;

public class CaptureService(ICaptureRepository captures, IAudioRecorder recorder, IApiGateway api, IClock clock)
{
    public Task<List<Capture>> GetInboxAsync() => captures.GetInboxAsync();

    public static CaptureSuggestionsDto? SuggestionsFor(Capture c) => c.ParseSuggestions();

    public async Task<Capture> AddTextAsync(string text)
    {
        var c = Capture.FromText(text, clock.UtcNow);
        await captures.SaveAsync(c);
        return c;
    }

    public Task<bool> PrepareVoiceAsync() => recorder.RequestPermissionAsync();
    public Task StartVoiceAsync() => recorder.StartAsync();

    public async Task<Capture> FinishVoiceAsync()
    {
        var path = await recorder.StopAsync();
        var c = Capture.FromAudio(path, clock.UtcNow);
        await captures.SaveAsync(c);
        return c;
    }

    /// <summary>
    /// The server creates the tasks and promises; the next sync brings them down.
    /// Needs the network: throws <see cref="OfflineException"/> and leaves the capture in the Inbox when offline.
    /// </summary>
    public async Task ConfirmAsync(Guid captureId, List<SuggestedItemDto> accepted)
    {
        var capture = await Require(captureId);
        await api.ConfirmCaptureAsync(capture.Id, new ConfirmCaptureRequestDto(accepted));
        capture.Confirm(clock.UtcNow);
        await captures.SaveAsync(capture);
    }

    public async Task DiscardAsync(Guid captureId)
    {
        var capture = await Require(captureId);
        capture.Discard(clock.UtcNow);
        await captures.SaveAsync(capture);
    }

    private async Task<Capture> Require(Guid id) =>
        await captures.GetAsync(id) is { IsDeleted: false } c ? c : throw new DomainException("That capture no longer exists.");
}
