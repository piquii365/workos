using System.Globalization;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Tasks.Logic;

/// <summary>Turns engine output into lines a person reads, e.g. "Client demo becomes late (due Fri 12 Dec, now Tue 16 Dec)".</summary>
public class ImpactQueries(ImpactRecorder recorder, ImpactEngine engine, IClock clock)
{
    public async Task<string> SummaryAsync(Guid taskId)
    {
        var (count, days) = await recorder.DelayCausedByAsync(taskId);
        if (count == 0 || days == 0) return "";
        var verb = days > 0 ? "Pushed" : "Pulled";
        return $"{verb} {count} {Plural(count, "task")} by {Math.Abs(days)} {Plural(Math.Abs(days), "day")} in total";
    }

    public async Task<List<string>> WhatIfLinesAsync(Guid taskId, int slipDays)
    {
        var graph = await recorder.LoadGraphAsync();
        if (!graph.Contains(taskId) || slipDays == 0) return [];
        var current = engine.Forecast(graph)[taskId].Finish;
        var rows = engine.WhatIf(graph, taskId, current.AddDays(slipDays));
        var after = engine.Forecast(graph, new Dictionary<Guid, DateTime> { [taskId] = current.AddDays(slipDays) });

        return rows.Select(r =>
        {
            var t = graph.Get(r.TaskId);
            var finish = Day(after[r.TaskId].Finish);
            return r.NewlyLate && t.DueAt is { } due
                ? $"{t.Title} becomes late (due {Day(due)}, now {finish})"
                : $"{t.Title} moves {Math.Abs(r.DaysMoved)} {Plural(Math.Abs(r.DaysMoved), "day")} (now {finish})";
        }).ToList();
    }

    public async Task<List<string>> WhyLateAsync(Guid taskId)
    {
        var graph = await recorder.LoadGraphAsync();
        if (!graph.Contains(taskId)) return [];
        var f = engine.Forecast(graph);
        return ImpactEngine.DrivingChain(taskId, f)
            .Select(id => $"Waiting on {graph.Get(id).Title} (finishes {Day(f[id].Finish)})")
            .ToList();
    }

    private string Day(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.LocalZone)
            .ToString("ddd d MMM", CultureInfo.InvariantCulture);

    private static string Plural(int n, string word) => n == 1 ? word : word + "s";
}
