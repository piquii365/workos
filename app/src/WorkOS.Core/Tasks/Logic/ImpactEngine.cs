using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Tasks.Logic;

public record TaskForecast(Guid TaskId, DateTime Start, DateTime Finish, Guid? DrivenBy, double SlackDays, bool IsLate);

public record ImpactRow(Guid TaskId, int DaysMoved, bool NewlyLate);

/// <summary>Forecasts when each task can really finish, given what blocks it. Pure calculation.</summary>
public class ImpactEngine(IClock clock, PlanningSettings settings)
{
    public Dictionary<Guid, TaskForecast> Forecast(TaskGraph g, IReadOnlyDictionary<Guid, DateTime>? overrides = null)
    {
        var today = clock.UtcNow.Date;
        var result = new Dictionary<Guid, TaskForecast>();

        foreach (var id in g.TopologicalOrder())
        {
            var t = g.Get(id);
            var start = Max(today, t.PlannedStart?.Date ?? today);
            Guid? drivenBy = null;

            foreach (var l in g.Predecessors(id))
            {
                // A predecessor not forecast yet is part of a loop: ignore that link rather than crash
                if (!result.TryGetValue(l.FromTaskId, out var blocker)) continue;
                var blockerFinish = blocker.Finish;
                if (l.ExpectedAt is { } promised && !g.Get(l.FromTaskId).IsDone)
                    blockerFinish = Max(blockerFinish, promised.Date);
                var earliest = blockerFinish.AddDays(l.LagDays);
                if (earliest > start) { start = earliest; drivenBy = l.FromTaskId; }
            }

            var finish = t.IsDone ? (t.DoneAt ?? today).Date
                : overrides != null && overrides.TryGetValue(id, out var forced) ? Max(forced.Date, start)
                : start.AddDays(EffortDays(t));

            var slack = t.DueAt is { } due ? (due.Date - finish).TotalDays : double.PositiveInfinity;
            result[id] = new TaskForecast(id, start, finish, drivenBy, slack, !t.IsDone && slack < 0);
        }
        return result;
    }

    /// <summary>The chain of blockers that sets this task's start, nearest first.</summary>
    public static List<Guid> DrivingChain(Guid taskId, IReadOnlyDictionary<Guid, TaskForecast> f)
    {
        var chain = new List<Guid>();
        var seen = new HashSet<Guid> { taskId };
        for (var c = f.GetValueOrDefault(taskId)?.DrivenBy; c is { } id && seen.Add(id); c = f.GetValueOrDefault(id)?.DrivenBy)
            chain.Add(id);
        return chain;
    }

    public static List<Guid> CriticalPath(IReadOnlyDictionary<Guid, TaskForecast> f)
    {
        if (f.Count == 0) return [];
        var last = f.Values.MaxBy(x => x.Finish)!.TaskId;
        var path = DrivingChain(last, f);
        path.Reverse();
        path.Add(last);
        return path;
    }

    /// <summary>What moves downstream if this task finishes on <paramref name="newFinish"/>.</summary>
    public List<ImpactRow> WhatIf(TaskGraph g, Guid taskId, DateTime newFinish)
    {
        var before = Forecast(g);
        var after = Forecast(g, new Dictionary<Guid, DateTime> { [taskId] = newFinish });
        return g.Downstream(taskId)
            .Where(id => before.ContainsKey(id) && after.ContainsKey(id))
            .Select(id => new ImpactRow(id, (after[id].Finish - before[id].Finish).Days,
                                        !before[id].IsLate && after[id].IsLate))
            .Where(r => r.DaysMoved != 0)
            .OrderByDescending(r => r.NewlyLate).ThenByDescending(r => r.DaysMoved)
            .ToList();
    }

    public int EffortDays(TaskItem t) =>
        Math.Max(1, (int)Math.Ceiling((t.EffortMinutes ?? settings.DefaultEffortMinutes) / (double)settings.FocusMinutesPerDay));

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
}
