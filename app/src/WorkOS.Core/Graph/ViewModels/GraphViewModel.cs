using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using WorkOS.Core.Graph.Logic;
using WorkOS.Core.Projects.Logic;
using WorkOS.Core.Shared.ViewModels;

namespace WorkOS.Core.Graph.ViewModels;

public partial class GraphViewModel(GraphService graph, ProjectService projects) : BaseViewModel
{
    public ObservableCollection<Project> Projects { get; } = [];

    /// <summary>Cytoscape elements as JSON. The view passes it to the page without knowing its shape.</summary>
    [ObservableProperty]
    public partial string ElementsJson { get; set; } = "{\"nodes\":[],\"edges\":[]}";

    [ObservableProperty]
    public partial GraphMode Mode { get; set; } = GraphMode.Map;

    [ObservableProperty]
    public partial Project? SelectedProject { get; set; }

    [ObservableProperty]
    public partial Guid? SelectedTaskId { get; set; }

    [ObservableProperty]
    public partial int SlipDays { get; set; } = 3;

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        if (Projects.Count == 0)
            foreach (var p in await projects.GetActiveAsync()) Projects.Add(p);
        await RebuildAsync();
    });

    [RelayCommand] private Task SelectTaskAsync(string id) => RunAsync(async () => { SelectedTaskId = Guid.Parse(id); await RebuildAsync(); });
    [RelayCommand] private Task SetModeAsync(GraphMode mode) => RunAsync(async () => { Mode = mode; await RebuildAsync(); });
    [RelayCommand] private Task SetSlipAsync(int days) => RunAsync(async () => { SlipDays = days; await RebuildAsync(); });

    partial void OnSelectedProjectChanged(Project? value) => LoadCommand.Execute(null);

    private async Task RebuildAsync() =>
        ElementsJson = await graph.BuildJsonAsync(SelectedProject?.Id, Mode, SelectedTaskId, SlipDays);
}
