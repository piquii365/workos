using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using WorkOS.Core.Promises.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Shared.ViewModels;

namespace WorkOS.Core.Promises.ViewModels;

public record PromiseGroup(string Name, List<Commitment> Items);

public partial class PromisesViewModel(CommitmentService commitments, IClock clock, IMessenger messenger) : BaseViewModel
{
    public ObservableCollection<PromiseGroup> Groups { get; } = [];

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var now = clock.UtcNow;
        var (_, endOfWeek) = clock.LocalWeekUtc();
        var open = await commitments.GetOpenAsync();
        Groups.Clear();
        AddGroup("Overdue", open.Where(c => c.IsOverdue(now)));
        AddGroup("This week", open.Where(c => c.DueAt >= now && c.DueAt < endOfWeek));
        AddGroup("Later", open.Where(c => c.DueAt is null || c.DueAt >= endOfWeek));
    });

    private void AddGroup(string name, IEnumerable<Commitment> items)
    {
        var list = items.ToList();
        if (list.Count > 0) Groups.Add(new PromiseGroup(name, list));
    }

    [RelayCommand]
    private Task KeepAsync(Commitment c) => RunAsync(async () =>
    {
        await commitments.KeepAsync(c.Id);
        messenger.Send(new DataChanged(DataChanged.Promises));
        await LoadAsync();
    });

    public Task RenegotiateAsync(Commitment c, DateTime newDue, string note) => RunAsync(async () =>
    {
        await commitments.RenegotiateAsync(c.Id, newDue, note);
        await LoadAsync();
    });
}
