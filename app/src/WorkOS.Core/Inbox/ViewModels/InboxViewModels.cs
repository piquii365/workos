using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Inbox.Logic;
using WorkOS.Core.Notes.Dto;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Sync.Interfaces;
using WorkOS.Core.Sync.Logic;

namespace WorkOS.Core.Inbox.ViewModels;

public partial class InboxViewModel(CaptureService captures, SyncService sync, IMessenger messenger) : BaseViewModel
{
    public ObservableCollection<CaptureCardViewModel> Cards { get; } = [];

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveTextCommand))]
    public partial string QuickText { get; set; } = "";

    [ObservableProperty]
    public partial bool IsRecording { get; set; }

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        Cards.Clear();
        foreach (var c in await captures.GetInboxAsync()) Cards.Add(new CaptureCardViewModel(c));
    });

    [RelayCommand(CanExecute = nameof(CanSaveText))]
    private Task SaveTextAsync() => RunAsync(async () =>
    {
        var c = await captures.AddTextAsync(QuickText);
        QuickText = "";
        Cards.Insert(0, new CaptureCardViewModel(c));
        _ = SyncQuietlyAsync();                       // the server starts sorting it straight away
    });

    private bool CanSaveText() => !string.IsNullOrWhiteSpace(QuickText);

    [RelayCommand]
    private Task ToggleRecordingAsync() => RunAsync(async () =>
    {
        if (!IsRecording)
        {
            if (!await captures.PrepareVoiceAsync())
                throw new DomainException("WorkOS needs the microphone to record a voice note.");
            await captures.StartVoiceAsync();
            IsRecording = true;
            return;
        }
        IsRecording = false;
        var c = await captures.FinishVoiceAsync();
        Cards.Insert(0, new CaptureCardViewModel(c));
        _ = SyncQuietlyAsync();
    });

    [RelayCommand]
    private Task ConfirmAsync(CaptureCardViewModel card) => RunAsync(async () =>
    {
        var accepted = card.Suggestions.Where(s => s.Accepted).Select(s => s.ToDto()).ToList();
        if (accepted.Count == 0) throw new DomainException("Tick at least one suggestion, or discard the capture.");
        try
        {
            await captures.ConfirmAsync(card.Id, accepted);
        }
        catch (OfflineException)
        {
            card.Notice = "Will confirm when you're back online.";
            throw;
        }
        Cards.Remove(card);
        messenger.Send(new DataChanged(DataChanged.Tasks));
        messenger.Send(new DataChanged(DataChanged.Promises));
    });

    [RelayCommand]
    private Task DiscardAsync(CaptureCardViewModel card) => RunAsync(async () =>
    {
        await captures.DiscardAsync(card.Id);
        Cards.Remove(card);
    });

    private async Task SyncQuietlyAsync()
    {
        try { await sync.SyncAsync(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { /* status shows on Today; the timer retries */ }
    }
}

public partial class CaptureCardViewModel : ObservableObject
{
    public CaptureCardViewModel(Capture capture)
    {
        Id = capture.Id;
        Text = capture.RawText ?? (capture.LocalAudioPath is not null ? "Voice note" : "");
        Status = capture.Status switch
        {
            CaptureStatus.New when capture.LocalAudioPath is not null => "Waiting to upload",
            CaptureStatus.New => "Waiting for suggestions",
            CaptureStatus.Uploaded => "Transcribing",
            CaptureStatus.Processed => "Ready to confirm",
            _ => ""
        };
        foreach (var s in capture.ParseSuggestions()?.Items ?? []) Suggestions.Add(new SuggestionRowViewModel(s));
    }

    public Guid Id { get; }
    public string Text { get; }
    public string Status { get; }
    public ObservableCollection<SuggestionRowViewModel> Suggestions { get; } = [];
    public bool HasSuggestions => Suggestions.Count > 0;

    [ObservableProperty]
    public partial string? Notice { get; set; }
}

/// <summary>One AI suggestion the user can edit or untick before confirming. The AI suggests; the user decides.</summary>
public partial class SuggestionRowViewModel(SuggestedItemDto source) : ObservableObject
{
    [ObservableProperty]
    public partial bool Accepted { get; set; } = true;

    [ObservableProperty]
    public partial string Title { get; set; } = source.Title ?? source.What ?? "";

    [ObservableProperty]
    public partial DateTime? Due { get; set; } = source.Due;

    public string Kind => source.Kind switch
    {
        "commitment" => "Promise",
        "waiting_on" => "Waiting on",
        "note_item" => "Note",
        _ => "Task"
    };

    public string? Reason => source.Reason;

    public SuggestedItemDto ToDto() => source.Kind == "commitment"
        ? source with { What = Title, Due = Due }
        : source with { Title = Title, Due = Due };
}
