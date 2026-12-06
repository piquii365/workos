using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Notes.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Shared.ViewModels;

namespace WorkOS.Core.Notes.ViewModels;

public partial class NotesViewModel(NoteService notes, INavigator nav) : BaseViewModel
{
    // For XAML buttons: {x:Static vm:NotesViewModel.MeetingKind}
    public static NoteKind QuickKind => NoteKind.Quick;
    public static NoteKind MeetingKind => NoteKind.Meeting;

    public ObservableCollection<Note> Notes { get; } = [];

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var list = string.IsNullOrWhiteSpace(Search) ? await notes.GetRecentAsync() : await notes.SearchAsync(Search);
        Notes.Clear();
        foreach (var n in list) Notes.Add(n);
    });

    partial void OnSearchChanged(string value) => LoadCommand.Execute(null);

    [RelayCommand]
    private Task NewAsync(NoteKind kind) =>
        nav.GoToAsync(Routes.NoteEditor, new Dictionary<string, object> { [Routes.NoteKindArg] = kind });

    [RelayCommand]
    private Task OpenAsync(Note note) =>
        nav.GoToAsync(Routes.NoteEditor, new Dictionary<string, object> { [Routes.NoteIdArg] = note.Id });
}

/// <summary>
/// Writes a note with autosave. Opens an existing note when given a NoteId (the guide always made a new one).
/// </summary>
public sealed partial class NoteEditorViewModel(NoteService notes, INavigator nav, IMessenger messenger)
    : BaseViewModel, INavigationTarget, IDisposable
{
    public static readonly TimeSpan AutosaveDelay = TimeSpan.FromSeconds(1);

    private Guid? _noteId;
    private CancellationTokenSource? _debounce;
    private bool _loading;

    [ObservableProperty]
    public partial string Body { get; set; } = "";

    [ObservableProperty]
    public partial string NoteTitle { get; set; } = "";

    [ObservableProperty]
    public partial bool IsMeeting { get; set; }

    public Task OnNavigatedToAsync(IDictionary<string, object> args) => RunAsync(async () =>
    {
        _loading = true;
        try
        {
            var note = args.TryGetValue(Routes.NoteIdArg, out var id)
                ? await notes.OpenAsync((Guid)id)
                : await notes.StartAsync(args.TryGetValue(Routes.NoteKindArg, out var k) ? (NoteKind)k : NoteKind.Quick, "");
            _noteId = note.Id;
            NoteTitle = note.Title;
            Body = note.Body;
            IsMeeting = note.Kind == NoteKind.Meeting;
            Title = IsMeeting ? "Meeting" : "Note";
        }
        finally { _loading = false; }
    });

    // Autosave about once a second while typing
    partial void OnBodyChanged(string value)
    {
        if (_loading || _noteId is null) return;
        _debounce?.Cancel();
        _debounce?.Dispose();
        _debounce = new CancellationTokenSource();
        _ = AutosaveAsync(_noteId.Value, value, _debounce.Token);
    }

    private async Task AutosaveAsync(Guid noteId, string body, CancellationToken token)
    {
        try
        {
            await Task.Delay(AutosaveDelay, token);
            await notes.SaveBodyAsync(noteId, body);
        }
        catch (OperationCanceledException) { }                 // a newer keystroke replaced this save
        catch (DomainException ex) { Message = ex.Message; }   // never lose an autosave failure silently
    }

    [RelayCommand]
    private Task FinishAsync() => RunAsync(async () =>
    {
        if (_noteId is not { } id) return;
        _debounce?.Cancel();                                   // the save below covers it
        await notes.SaveBodyAsync(id, Body);
        if (!string.IsNullOrWhiteSpace(NoteTitle)) await notes.RetitleAsync(id, NoteTitle);
        var items = await notes.FinishAsync(id);
        messenger.Send(new DataChanged(DataChanged.Notes));
        if (items.Count > 0)
            await nav.GoToAsync(Routes.Triage, new Dictionary<string, object> { [Routes.NoteIdArg] = id });
        else
            await nav.BackAsync();
    });

    public void Dispose()
    {
        _debounce?.Cancel();
        _debounce?.Dispose();
    }
}

public partial class TriageViewModel(NoteService notes, INoteQueries queries, IMessenger messenger) : BaseViewModel, INavigationTarget
{
    public ObservableCollection<NoteItem> Open { get; } = [];

    public bool AllDecided => Open.Count == 0;

    public Task OnNavigatedToAsync(IDictionary<string, object> args) => RunAsync(async () =>
    {
        var (note, items) = await queries.GetWithItemsAsync((Guid)args[Routes.NoteIdArg]);
        Title = $"Decide: {note.Title}";
        Open.Clear();
        foreach (var i in items.Where(i => i.IsOpenLoop)) Open.Add(i);
        OnPropertyChanged(nameof(AllDecided));
    });

    [RelayCommand] private Task MakeTaskAsync(NoteItem i) => Do(i, () => notes.MakeTaskAsync(i.Id), DataChanged.Tasks);
    [RelayCommand] private Task MakePromiseAsync(NoteItem i) => Do(i, () => notes.MakePromiseAsync(i.Id), DataChanged.Promises);
    [RelayCommand] private Task FileAsync(NoteItem i) => Do(i, () => notes.FileAsync(i.Id), null);
    [RelayCommand] private Task DismissAsync(NoteItem i) => Do(i, () => notes.DismissAsync(i.Id), null);

    private Task Do(NoteItem item, Func<Task> action, string? alsoChanged) => RunAsync(async () =>
    {
        await action();
        Open.Remove(item);
        OnPropertyChanged(nameof(AllDecided));
        messenger.Send(new DataChanged(DataChanged.Notes));
        if (alsoChanged is not null) messenger.Send(new DataChanged(alsoChanged));
    });
}

public partial class OpenLoopsViewModel(NoteService notes, INavigator nav, IClock clock) : BaseViewModel
{
    public ObservableCollection<OpenLoopRow> Rows { get; } = [];

    [ObservableProperty]
    public partial int Count { get; set; }

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var items = await notes.GetOpenLoopsAsync();
        Rows.Clear();
        foreach (var i in items) Rows.Add(new OpenLoopRow(i, (clock.UtcNow - i.CreatedAt).Days));
        Count = Rows.Count;
    });

    [RelayCommand]
    private Task OpenAsync(OpenLoopRow row) =>
        nav.GoToAsync(Routes.Triage, new Dictionary<string, object> { [Routes.NoteIdArg] = row.Item.NoteId });
}

public record OpenLoopRow(NoteItem Item, int AgeDays)
{
    public string Age => AgeDays switch { 0 => "today", 1 => "1 day", _ => $"{AgeDays} days" };
    public bool IsOld => AgeDays > 7;
}
