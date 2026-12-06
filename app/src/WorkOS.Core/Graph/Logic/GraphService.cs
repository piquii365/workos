using System.Text.Json;
using System.Text.Json.Serialization;
using WorkOS.Core.Tasks.Interfaces;
using WorkOS.Core.Tasks.Logic;

namespace WorkOS.Core.Graph.Logic;

public enum GraphMode { Map, Impact, WhyLate, Critical }

// Cytoscape's element format: { nodes: [{ data: {...} }], edges: [{ data: {...} }] }
public record GraphNodeData(string Id, string Label, string State, int Downstream, bool Critical,
    bool Highlighted, int DaysMoved, bool External);

public record GraphEdgeData(string Id, string Source, string Target, string Type, int Lag);

public record GraphNode(GraphNodeData Data);

public record GraphEdge(GraphEdgeData Data);

public record GraphElements(List<GraphNode> Nodes, List<GraphEdge> Edges);

/// <summary>Builds the graph page's elements. States, colours and numbers are decided here; the JavaScript only draws.</summary>
public class GraphService(ImpactRecorder recorder, ImpactEngine engine, ITaskRepository tasks)
{
    public async Task<GraphElements> BuildAsync(Guid? projectId, GraphMode mode, Guid? selected = null, int slipDays = 0)
    {
        var graph = await recorder.LoadGraphAsync();
        var inScope = projectId is { } p
            ? (await tasks.GetByProjectAsync(p)).Select(t => t.Id).Where(graph.Contains).ToHashSet()
            : graph.Tasks.Select(t => t.Id).ToHashSet();

        var f = engine.Forecast(graph);
        var critical = mode == GraphMode.Critical ? ImpactEngine.CriticalPath(f).ToHashSet() : [];
        var highlighted = new HashSet<Guid>();
        Dictionary<Guid, int> moved = [];

        if (selected is { } s && graph.Contains(s))
        {
            if (mode == GraphMode.Impact)
            {
                moved = engine.WhatIf(graph, s, f[s].Finish.AddDays(slipDays)).ToDictionary(r => r.TaskId, r => r.DaysMoved);
                highlighted = graph.Downstream(s);
            }
            else if (mode == GraphMode.WhyLate)
            {
                highlighted = ImpactEngine.DrivingChain(s, f).ToHashSet();
            }
        }

        var nodes = graph.Tasks.Where(t => inScope.Contains(t.Id)).Select(t => new GraphNode(new GraphNodeData(
            t.Id.ToString(),
            t.Title,
            t.IsDone ? "done" : f[t.Id].IsLate ? "late" : t.Status == TaskStatus.InProgress ? "active" : "open",
            graph.Downstream(t.Id).Count,
            critical.Contains(t.Id),
            highlighted.Contains(t.Id) || t.Id == selected,
            moved.GetValueOrDefault(t.Id),
            t.IsExternal))).ToList();

        var edges = inScope.SelectMany(graph.Successors)
            .Where(l => inScope.Contains(l.ToTaskId))
            .Select(l => new GraphEdge(new GraphEdgeData(
                l.Id.ToString(), l.FromTaskId.ToString(), l.ToTaskId.ToString(),
                l.Type == LinkType.WaitingOn ? "waiting_on" : "blocks", l.LagDays)))
            .ToList();

        return new GraphElements(nodes, edges);
    }

    public async Task<string> BuildJsonAsync(Guid? projectId, GraphMode mode, Guid? selected = null, int slipDays = 0) =>
        JsonSerializer.Serialize(await BuildAsync(projectId, mode, selected, slipDays), GraphJsonContext.Default.GraphElements);
}

[System.Text.Json.Serialization.JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
[System.Text.Json.Serialization.JsonSerializable(typeof(GraphElements))]
internal sealed partial class GraphJsonContext : System.Text.Json.Serialization.JsonSerializerContext;
