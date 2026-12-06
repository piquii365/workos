using System.Globalization;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Tasks.Interfaces;

namespace WorkOS.Core.Tasks.Logic;

/// <summary>Wraps a change with "forecast before, forecast after" and records what moved downstream.</summary>
public class ImpactRecorder(ITaskRepository tasks, ITaskLinkRepository links,
                            ITaskEventRepository events, ImpactEngine engine, IClock clock)
{
    private const string DateFormat = "yyyy-MM-dd";

    // Loading every task twice per change is fine for one person's few hundred tasks.
    public async Task<TaskGraph> LoadGraphAsync() =>
        new(await tasks.GetAllAsync(), await links.GetAllActiveAsync());

    public async Task TrackAsync(Guid changedTaskId, string? reason, Func<Task> change)
    {
        var before = engine.Forecast(await LoadGraphAsync());
        await change();
        var graph = await LoadGraphAsync();
        var after = engine.Forecast(graph);
        var now = clock.UtcNow;

        var moved = graph.Downstream(changedTaskId)
            .Where(id => before.ContainsKey(id) && after.ContainsKey(id) && before[id].Finish != after[id].Finish)
            .Select(id => TaskEvent.Record(id, TaskEventKind.ForecastMoved, now,
                before[id].Finish.ToString(DateFormat, CultureInfo.InvariantCulture),
                after[id].Finish.ToString(DateFormat, CultureInfo.InvariantCulture),
                reason, changedTaskId))
            .ToList();

        if (moved.Count > 0) await events.AddRangeAsync(moved);
    }

    /// <summary>Total days this task has pushed other tasks back (net of any pulls forward).</summary>
    public async Task<(int Tasks, int Days)> DelayCausedByAsync(Guid taskId)
    {
        var moves = (await events.GetCausedByAsync(taskId))
            .Where(e => e.Kind == TaskEventKind.ForecastMoved && e.OldValue is not null && e.NewValue is not null)
            .Select(e => (e.TaskId, Days: (Parse(e.NewValue!) - Parse(e.OldValue!)).Days))
            .ToList();
        return (moves.Select(m => m.TaskId).Distinct().Count(), moves.Sum(m => m.Days));
    }

    private static DateTime Parse(string s) => DateTime.ParseExact(s, DateFormat, CultureInfo.InvariantCulture);
}
