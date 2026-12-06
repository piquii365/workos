using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using WorkOS.Core.Notes.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Sync.Logic;
using WorkOS.Core.Tasks.ViewModels;
using WorkOS.Core.Today.Logic;

namespace WorkOS.Core.Today.ViewModels;

public partial class TodayViewModel : BaseViewModel, IRecipient<DataChanged>
{
    private readonly TodayService _today;
    private readonly SyncService _sync;
    private readonly FollowUpService _followUps;
    private readonly INavigator _nav;
    private readonly IClock _clock;

    public ObservableCollection<TaskRowViewModel> Tasks { get; } = [];
    public ObservableCollection<Commitment> PromisesDue { get; } = [];

    [ObservableProperty] public partial int OpenLoops { get; set; }
    [ObservableProperty] public partial int OldLoops { get; set; }
    [ObservableProperty] public partial int OpenPromises { get; set; }
    [ObservableProperty] public partial string SyncText { get; set; } = "";

    public TodayViewModel(TodayService today, SyncService sync, FollowUpService followUps, INavigator nav,
                          IClock clock, IMessenger messenger)
    {
        (_today, _sync, _followUps, _nav, _clock) = (today, sync, followUps, nav, clock);
        Title = "Today";
        messenger.Register(this);
        _sync.StatusChanged += (_, _) => SyncText = Describe(_sync);
    }

    public void Receive(DataChanged message) => LoadCommand.Execute(null);

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await _followUps.RunDueAsync();                      // local backup for the server's push nudges
        var s = await _today.GetAsync();
        var now = _clock.UtcNow;
        Tasks.Clear();
        foreach (var t in s.Overdue.Concat(s.DueToday)) Tasks.Add(new TaskRowViewModel(t, now, _clock.LocalZone));
        PromisesDue.Clear();
        foreach (var c in s.PromisesDue) PromisesDue.Add(c);
        (OpenLoops, OldLoops, OpenPromises) = (s.OpenLoops, s.OldLoops, s.OpenPromises);
        SyncText = Describe(_sync);
    });

    [RelayCommand]
    private Task SyncNowAsync() => RunAsync(async () => { await _sync.SyncAsync(); await LoadAsync(); }, allowWhileBusy: true);

    [RelayCommand] private Task OpenLoopsAsync() => _nav.GoToAsync(Routes.OpenLoops);
    [RelayCommand] private Task OpenPromisesAsync() => _nav.GoToAsync(Routes.Promises);

    private static string Describe(SyncService s) => s.Status switch
    {
        SyncStatus.Syncing => "Syncing…",
        SyncStatus.Offline => "Offline: changes are saved on this device",
        SyncStatus.SignedOut => "Signed out",
        SyncStatus.Error => "Sync failed: " + s.LastError,
        _ => s.LastSuccess is { } t ? $"Synced {t.ToLocalTime():HH:mm}" : ""
    };
}
