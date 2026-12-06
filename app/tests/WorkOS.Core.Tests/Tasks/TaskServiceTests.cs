using NSubstitute;

namespace WorkOS.Core.Tests.Tasks;

public sealed class TaskServiceTests : IAsyncLifetime
{
    private readonly Harness _h = new();
    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _h.DisposeAsync();

    [Fact]
    public async Task Create_records_history_and_plans_a_reminder()
    {
        var due = _h.Clock.UtcNow.AddDays(1);
        var t = await _h.TaskService.CreateAsync("Report", due: due);

        (await _h.Events.GetForTaskAsync(t.Id)).Should().ContainSingle(e => e.Kind == TaskEventKind.Created);
        await _h.Scheduler.Received().ScheduleAsync($"task:{t.Id}", "Report", Arg.Any<string>(), due.AddHours(-2), $"task/{t.Id}");
    }

    [Fact]
    public async Task Reschedule_records_the_change_and_what_moved_downstream()
    {
        var a = await _h.TaskService.CreateAsync("A");
        var b = await _h.TaskService.CreateAsync("B");
        (await _h.TaskService.LinkAsync(a.Id, b.Id, LinkType.Blocks)).Success.Should().BeTrue();
        await _h.TaskService.PlanStartAsync(a.Id, _h.Clock.UtcNow.AddDays(3), "Waiting for budget");

        var moved = (await _h.Events.GetForTaskAsync(b.Id)).Where(e => e.Kind == TaskEventKind.ForecastMoved).ToList();
        moved.Select(e => e.Reason).Should().Equal("Dependency added", "Waiting for budget");
        moved.Should().OnlyContain(e => e.CausedByTaskId == a.Id);
        moved[1].OldValue.Should().Be("2026-12-09");
        moved[1].NewValue.Should().Be("2026-12-12");
        (await _h.Recorder.DelayCausedByAsync(a.Id)).Should().Be((1, 4));   // 1 day from the link, 3 from the slip
    }

    [Fact]
    public async Task Reschedule_records_old_and_new_dates()
    {
        var t = await _h.TaskService.CreateAsync("A", due: _h.Clock.UtcNow.AddDays(1));
        await _h.TaskService.RescheduleAsync(t.Id, _h.Clock.UtcNow.AddDays(4), "Client asked");
        var e = (await _h.Events.GetForTaskAsync(t.Id)).Single(x => x.Kind == TaskEventKind.DueChanged);
        e.OldValue.Should().StartWith("2026-12-08");
        e.NewValue.Should().StartWith("2026-12-11");
        e.Reason.Should().Be("Client asked");
    }

    [Fact]
    public async Task A_loop_is_refused_with_its_path()
    {
        var a = await _h.TaskService.CreateAsync("A");
        var b = await _h.TaskService.CreateAsync("B");
        var c = await _h.TaskService.CreateAsync("C");
        await _h.TaskService.LinkAsync(a.Id, b.Id, LinkType.Blocks);
        await _h.TaskService.LinkAsync(b.Id, c.Id, LinkType.Blocks);

        var result = await _h.TaskService.LinkAsync(c.Id, a.Id, LinkType.Blocks);

        result.Success.Should().BeFalse();
        result.LoopPath.Should().Equal(a.Id, b.Id, c.Id);
        (await _h.Links.GetAllActiveAsync()).Should().HaveCount(2);
    }

    [Fact]
    public async Task Complete_cancels_the_reminder_and_hides_the_task()
    {
        var t = await _h.TaskService.CreateAsync("A");
        await _h.TaskService.CompleteAsync(t.Id);
        _h.Scheduler.Received().Cancel($"task:{t.Id}");
        (await _h.TaskService.GetOpenAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Deleting_a_task_also_removes_its_links()
    {
        var a = await _h.TaskService.CreateAsync("A");
        var b = await _h.TaskService.CreateAsync("B");
        await _h.TaskService.LinkAsync(a.Id, b.Id, LinkType.Blocks);
        await _h.TaskService.DeleteAsync(a.Id);
        (await _h.Links.GetAllActiveAsync()).Should().BeEmpty();
        await FluentActions.Awaiting(() => _h.TaskService.CompleteAsync(a.Id)).Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Capacity_counts_this_weeks_and_overdue_open_tasks()
    {
        await _h.TaskService.CreateAsync("Overdue", due: _h.Clock.UtcNow.AddDays(-3), effortMinutes: 120);
        await _h.TaskService.CreateAsync("This week", due: _h.Clock.UtcNow.AddDays(2), effortMinutes: 600);
        await _h.TaskService.CreateAsync("Next week", due: _h.Clock.UtcNow.AddDays(9), effortMinutes: 600);

        var check = await _h.TaskService.CheckCapacityAsync(newTaskMinutes: 60, meetingMinutes: 300);

        check.CommittedMinutes.Should().Be(780);
        check.AvailableMinutes.Should().Be(5 * 240 - 300);
        check.IsOver.Should().BeFalse();
    }
}
