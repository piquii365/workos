using WorkOS.Core.Tasks.Logic;

namespace WorkOS.Core.Tests.Tasks;

public class CapacityGuardTests
{
    private readonly CapacityGuard _guard = new(new PlanningSettings());
    private static readonly DateTime Now = Dates.Monday0600Utc;

    [Fact]
    public void Untimed_tasks_count_as_the_default_effort()
    {
        var check = _guard.Check([TaskItem.Create("A", Now), TaskItem.Create("B", Now)], 1, 0);
        check.CommittedMinutes.Should().Be(120);
        check.AvailableMinutes.Should().Be(240);
        check.IsOver.Should().BeFalse();
    }

    [Fact]
    public void Meetings_reduce_what_is_available_and_a_new_task_can_tip_it_over()
    {
        var check = _guard.Check([TaskItem.Create("A", Now)], 1, meetingMinutes: 150, newTaskMinutes: 60);
        check.AvailableMinutes.Should().Be(90);
        check.OverByMinutes.Should().Be(30);
        check.Message.Should().Be("This puts you 0.5 hours over this week.");
    }

    [Fact]
    public void Done_tasks_dont_count()
    {
        var t = TaskItem.Create("A", Now);
        t.Complete(Now);
        _guard.Check([t], 1, 0).CommittedMinutes.Should().Be(0);
    }

    [Theory]
    [InlineData("2026-12-07", 5)]   // Monday
    [InlineData("2026-12-11", 1)]   // Friday
    [InlineData("2026-12-12", 0)]   // Saturday
    public void Remaining_work_days(string day, int expected) =>
        CapacityGuard.RemainingWorkDays(DateTime.Parse(day, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(expected);
}
