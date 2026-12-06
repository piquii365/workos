namespace WorkOS.Core.Tasks.Logic;

/// <summary>Tasks and the links that affect their schedule (Blocks, WaitingOn). Pure, no I/O.</summary>
public class TaskGraph
{
    private readonly Dictionary<Guid, TaskItem> _tasks;
    private readonly Dictionary<Guid, List<TaskLink>> _out = [];
    private readonly Dictionary<Guid, List<TaskLink>> _in = [];

    public TaskGraph(IEnumerable<TaskItem> tasks, IEnumerable<TaskLink> links)
    {
        _tasks = tasks.Where(t => !t.IsDeleted).ToDictionary(t => t.Id);
        foreach (var l in links.Where(l => l.AffectsSchedule
                                       && _tasks.ContainsKey(l.FromTaskId) && _tasks.ContainsKey(l.ToTaskId)))
        {
            Add(_out, l.FromTaskId, l);
            Add(_in, l.ToTaskId, l);
        }
    }

    public IEnumerable<TaskItem> Tasks => _tasks.Values;
    public bool Contains(Guid id) => _tasks.ContainsKey(id);
    public TaskItem Get(Guid id) => _tasks[id];
    public IReadOnlyList<TaskLink> Successors(Guid id) => _out.GetValueOrDefault(id) ?? [];
    public IReadOnlyList<TaskLink> Predecessors(Guid id) => _in.GetValueOrDefault(id) ?? [];

    public bool WouldCreateCycle(Guid from, Guid to) => from == to || PathBetween(to, from).Count > 0;

    /// <summary>Task ids from start to end following schedule links, or empty if there's no path.</summary>
    public List<Guid> PathBetween(Guid start, Guid end)
    {
        var cameFrom = new Dictionary<Guid, Guid>();
        var queue = new Queue<Guid>([start]);
        var seen = new HashSet<Guid> { start };
        while (queue.Count > 0)
        {
            var n = queue.Dequeue();
            if (n == end)
            {
                var path = new List<Guid> { end };
                while (cameFrom.TryGetValue(path[^1], out var prev)) path.Add(prev);
                path.Reverse();
                return path;
            }
            foreach (var l in Successors(n))
                if (seen.Add(l.ToTaskId)) { cameFrom[l.ToTaskId] = n; queue.Enqueue(l.ToTaskId); }
        }
        return [];
    }

    public HashSet<Guid> Downstream(Guid id)
    {
        var found = new HashSet<Guid>();
        var queue = new Queue<Guid>([id]);
        while (queue.Count > 0)
            foreach (var l in Successors(queue.Dequeue()))
                if (found.Add(l.ToTaskId)) queue.Enqueue(l.ToTaskId);
        found.Remove(id);
        return found;
    }

    /// <summary>
    /// Every task, blockers before the tasks they block. Tasks caught in a loop (which the app refuses,
    /// but a sync from another device could still bring) come last, so nothing goes missing.
    /// </summary>
    public List<Guid> TopologicalOrder()
    {
        var (order, complete) = Kahn();
        if (!complete)
        {
            var placed = order.ToHashSet();
            order.AddRange(_tasks.Keys.Where(id => !placed.Contains(id)));
        }
        return order;
    }

    public bool HasCycle() => !Kahn().Complete;

    private (List<Guid> Order, bool Complete) Kahn()
    {
        var inDegree = _tasks.Keys.ToDictionary(id => id, id => Predecessors(id).Count);
        var ready = new Queue<Guid>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var order = new List<Guid>(_tasks.Count);
        while (ready.Count > 0)
        {
            var id = ready.Dequeue();
            order.Add(id);
            foreach (var l in Successors(id))
                if (--inDegree[l.ToTaskId] == 0) ready.Enqueue(l.ToTaskId);
        }
        return (order, order.Count == _tasks.Count);
    }

    private static void Add(Dictionary<Guid, List<TaskLink>> map, Guid key, TaskLink l)
    {
        if (!map.TryGetValue(key, out var list)) map[key] = list = [];
        list.Add(l);
    }
}
