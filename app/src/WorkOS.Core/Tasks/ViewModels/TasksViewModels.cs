using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.Globalization;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Tasks.Logic;

namespace WorkOS.Core.Tasks.ViewModels;

public partial class TasksViewModel : BaseViewModel, IRecipient<DataChanged>
{
    private readonly TaskService _tasks;
    private readonly INavigator _nav;
    private readonly IClock _clock;
    private readonly IMessenger _messenger;

    public ObservableCollection<TaskRowViewModel> Rows { get; } = [];

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string NewTitle { get; set; } = "";

    [ObservableProperty]
    public partial bool OverdueOnly { get; set; }

    public TasksViewModel(TaskService tasks, INavigator nav, IClock clock, IMessenger messenger)
    {
        (_tasks, _nav, _clock, _messenger) = (tasks, nav, clock, messenger);
        Title = "Tasks";
        messenger.Register(this);                     // weak reference: no leak
    }

    public void Receive(DataChanged message)
    {
        if (message.Area == DataChanged.Tasks) LoadCommand.Execute(null);
    }

    partial void OnOverdueOnlyChanged(bool value) => LoadCommand.Execute(null);

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var now = _clock.UtcNow;
        var items = await _tasks.GetOpenAsync();
        if (OverdueOnly) items = items.Where(t => t.IsOverdue(now)).ToList();
        Rows.Clear();
        foreach (var t in items) Rows.Add(new TaskRowViewModel(t, now, _clock.LocalZone));
    });

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private Task AddAsync() => RunAsync(async () =>
    {
        await _tasks.CreateAsync(NewTitle);
        NewTitle = "";
        await ReloadAsync();
    });

    private bool CanAdd() => !string.IsNullOrWhiteSpace(NewTitle);

    [RelayCommand]
    private Task CompleteAsync(TaskRowViewModel row) => RunAsync(async () =>
    {
        await _tasks.CompleteAsync(row.Id);
        Rows.Remove(row);
        _messenger.Send(new DataChanged(DataChanged.Tasks));
    });

    [RelayCommand]
    private Task OpenAsync(TaskRowViewModel row) =>
        _nav.GoToAsync(Routes.TaskDetail, new Dictionary<string, object> { [Routes.TaskIdArg] = row.Id });

    private async Task ReloadAsync()
    {
        var now = _clock.UtcNow;
        Rows.Clear();
        foreach (var t in await _tasks.GetOpenAsync()) Rows.Add(new TaskRowViewModel(t, now, _clock.LocalZone));
    }
}

/// <summary>What one row shows: shaped for the screen, so XAML stays simple.</summary>
public class TaskRowViewModel(TaskItem task, DateTime now, TimeZoneInfo zone)
{
    public Guid Id => task.Id;
    public string Title => task.Title;
    public bool IsOverdue => task.IsOverdue(now);
    public DateTime? DueAt => task.DueAt;
    public Priority Priority => task.Priority;
    public bool IsInProgress => task.Status == TaskStatus.InProgress;

    public string DueText => task.DueAt is not { } due ? ""
        : (IsOverdue ? "Overdue · " : "Due ") +
          TimeZoneInfo.ConvertTimeFromUtc(due, zone).ToString("ddd d MMM, HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}

public partial class TaskDetailViewModel(TaskService tasks, ImpactQueries impact, INavigator nav, IMessenger messenger)
    : BaseViewModel, INavigationTarget
{
    private Guid _id;

    [ObservableProperty]
    public partial TaskItem? Item { get; set; }      // not "Task": a property named Task hides the Task type

    [ObservableProperty]
    public partial string ImpactSummary { get; set; } = "";

    [ObservableProperty]
    public partial int SlipDays { get; set; }

    [ObservableProperty]
    public partial DateTime? NewDue { get; set; }

    [ObservableProperty]
    public partial string RescheduleReason { get; set; } = "";

    public ObservableCollection<string> WhatIfLines { get; } = [];
    public ObservableCollection<string> WhyLateLines { get; } = [];

    public Task OnNavigatedToAsync(IDictionary<string, object> args)
    {
        _id = (Guid)args[Routes.TaskIdArg];
        return RunAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        Item = await tasks.GetAsync(_id);
        Title = Item?.Title ?? "Task";
        NewDue = Item?.DueAt;
        ImpactSummary = await impact.SummaryAsync(_id);
        WhyLateLines.Clear();
        foreach (var line in await impact.WhyLateAsync(_id)) WhyLateLines.Add(line);
    }

    partial void OnSlipDaysChanged(int value) => RefreshWhatIfCommand.Execute(value);

    [RelayCommand]
    private Task RefreshWhatIfAsync(int days) => RunAsync(async () =>
    {
        var lines = days == 0 ? [] : await impact.WhatIfLinesAsync(_id, days);
        WhatIfLines.Clear();
        foreach (var line in lines) WhatIfLines.Add(line);
    }, allowWhileBusy: true);

    [RelayCommand]
    private Task RescheduleAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(RescheduleReason))
            throw new DomainException("Say why the date is moving. It helps when you look back.");
        await tasks.RescheduleAsync(_id, NewDue, RescheduleReason.Trim());
        messenger.Send(new DataChanged(DataChanged.Tasks));
        await nav.BackAsync();
    });

    [RelayCommand]
    private Task StartAsync() => RunAsync(async () => { await tasks.StartAsync(_id); await LoadAsync(); });

    [RelayCommand]
    private Task CompleteAsync() => RunAsync(async () =>
    {
        await tasks.CompleteAsync(_id);
        messenger.Send(new DataChanged(DataChanged.Tasks));
        await nav.BackAsync();
    });
}
