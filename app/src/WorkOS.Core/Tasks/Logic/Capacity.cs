namespace WorkOS.Core.Tasks.Logic;

public class PlanningSettings
{
    public int FocusMinutesPerDay { get; init; } = 240;      // real task time after meetings
    public int DefaultEffortMinutes { get; init; } = 60;
    public int WorkDaysPerWeek { get; init; } = 5;
}

public record CapacityCheck(int CommittedMinutes, int AvailableMinutes)
{
    public int OverByMinutes => Math.Max(0, CommittedMinutes - AvailableMinutes);
    public bool IsOver => OverByMinutes > 0;
    public string Message => IsOver
        ? $"This puts you {OverByMinutes / 60.0:0.#} hours over this week."
        : $"{(AvailableMinutes - CommittedMinutes) / 60.0:0.#} hours still free this week.";
}

/// <summary>Answers "does this fit my week?" before you agree to something.</summary>
public class CapacityGuard(PlanningSettings settings)
{
    public CapacityCheck Check(IEnumerable<TaskItem> openThisWeek, int remainingWorkDays,
                               int meetingMinutes, int? newTaskMinutes = null)
    {
        var committed = openThisWeek.Where(t => !t.IsDone)
                                    .Sum(t => t.EffortMinutes ?? settings.DefaultEffortMinutes) + (newTaskMinutes ?? 0);
        var available = Math.Max(0, Math.Max(0, remainingWorkDays) * settings.FocusMinutesPerDay - meetingMinutes);
        return new CapacityCheck(committed, available);
    }

    /// <summary>Weekdays left this week, counting today. Weekends count as zero.</summary>
    public static int RemainingWorkDays(DateTime localToday)
    {
        var days = 0;
        for (var d = localToday.Date; d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday; d = d.AddDays(1))
            days++;
        return days;
    }
}
