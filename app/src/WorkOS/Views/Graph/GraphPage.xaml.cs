using System.ComponentModel;
using System.Text.Json;
using WorkOS.Core.Graph.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Graph;

public partial class GraphPage : ViewModelPage<GraphViewModel>
{
    private bool _pageReady;

    public GraphPage(GraphViewModel vm) : base(vm)
    {
        InitializeComponent();
        vm.PropertyChanged += OnViewModelChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
        await SendElementsAsync();
    }

    private async void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GraphViewModel.ElementsJson)) await SendElementsAsync();
    }

    private async Task SendElementsAsync()
    {
        if (!_pageReady) return;     // the page asks for elements once its script has loaded
        // Serialize the JSON as a JS string literal, so nothing in a task title can break out of it
        await GraphView.EvaluateJavaScriptAsync($"loadGraph({JsonSerializer.Serialize(ViewModel.ElementsJson)})");
    }

    private async void OnRawMessageReceived(object? sender, HybridWebViewRawMessageReceivedEventArgs e)
    {
        var message = e.Message ?? "";
        if (message == "ready")
        {
            _pageReady = true;
            await SendElementsAsync();
        }
        else if (message.StartsWith("node:", StringComparison.Ordinal))
        {
            await ViewModel.SelectTaskCommand.ExecuteAsync(message["node:".Length..]);
        }
    }
}
