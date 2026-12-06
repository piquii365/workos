using WorkOS.Core.Tasks.Logic;

namespace WorkOS.Core.Tests.Tasks;

public class ImpactEngineTests
{
    private readonly FakeClock _clock = new(Dates.Monday0600Utc);
    private ImpactEngine Engine => new(_clock, new PlanningSettings());
    private DateTime Today => _clock.UtcNow.Date;

    [Fact]
    public void Slip_moves_every_task_downstream()
    {
        var (a, b, c) = (T("A"), T("B"), T("C"));
        var g = new TaskGraph([a, b, c], [L(a, b), L(b, c)]);

        var rows = Engine.WhatIf(g, a.Id, _clock.UtcNow.AddDays(4));

        rows.Select(r => r.TaskId).Should().BeEquivalentTo([b.Id, c.Id]);
        rows.Should().OnlyContain(r => r.DaysMoved == 3);
    }

    [Fact]
    public void Five_task_chain_forecasts_in_order()
    {
        var tasks = Enumerable.Range(1, 5).Select(i => T($"T{i}")).ToList();
        var links = tasks.Zip(tasks.Skip(1), (x, y) => L(x, y)).ToList();
        var f = Engine.Forecast(new TaskGraph(tasks, links));

        tasks.Select(t => (f[t.Id].Finish - Today).Days).Should().Equal(1, 2, 3, 4, 5);
        f[tasks[4].Id].DrivenBy.Should().Be(tasks[3].Id);
        ImpactEngine.CriticalPath(f).Should().Equal(tasks.Select(t => t.Id));
    }

    [Fact]
    public void Slack_absorbs_a_slip()
    {
        var (a, b) = (T("A"), T("B", dueInDays: 10));
        var g = new TaskGraph([a, b], [L(a, b)]);

        var rows = Engine.WhatIf(g, a.Id, Today.AddDays(3));

        rows.Should().ContainSingle(r => r.TaskId == b.Id && r.DaysMoved == 2 && !r.NewlyLate);
    }

    [Fact]
    public void A_slip_past_the_due_date_makes_the_task_newly_late()
    {
        var (a, b) = (T("A"), T("B", dueInDays: 2));
        var rows = Engine.WhatIf(new TaskGraph([a, b], [L(a, b)]), a.Id, Today.AddDays(5));
        rows.Single().NewlyLate.Should().BeTrue();
    }

    [Fact]
    public void Two_blockers_the_later_one_drives()
    {
        var a = T("A");
        var b = T("B", effort: 480);    // two days at 240 focus minutes a day
        var c = T("C");
        var f = Engine.Forecast(new TaskGraph([a, b, c], [L(a, c), L(b, c)]));

        f[c.Id].DrivenBy.Should().Be(b.Id);
        f[c.Id].Start.Should().Be(Today.AddDays(2));
    }

    [Fact]
    public void Waiting_on_uses_the_promised_date_while_not_delivered()
    {
        var external = T("Their part");
        var mine = T("Mine");
        var link = L(external, mine, LinkType.WaitingOn);
        link.ExpectedAt = Today.AddDays(6);

        var f = Engine.Forecast(new TaskGraph([external, mine], [link]));

        f[mine.Id].Start.Should().Be(Today.AddDays(6));
    }

    [Fact]
    public void Waiting_on_a_delivered_task_ignores_the_passed_promise()
    {
        var external = T("Their part");
        external.Complete(_clock.UtcNow);
        var mine = T("Mine");
        var link = L(external, mine, LinkType.WaitingOn);
        link.ExpectedAt = Today.AddDays(6);

        var f = Engine.Forecast(new TaskGraph([external, mine], [link]));

        f[mine.Id].Start.Should().Be(Today);
    }

    [Fact]
    public void Lag_days_push_the_start()
    {
        var (a, b) = (T("A"), T("B"));
        var f = Engine.Forecast(new TaskGraph([a, b], [L(a, b, lag: 2)]));
        f[b.Id].Start.Should().Be(Today.AddDays(3));
    }

    [Fact]
    public void Loop_is_detected_with_its_path()
    {
        var (a, b, c) = (T("A"), T("B"), T("C"));
        var g = new TaskGraph([a, b, c], [L(a, b), L(b, c)]);
        g.WouldCreateCycle(c.Id, a.Id).Should().BeTrue();
        g.PathBetween(a.Id, c.Id).Should().Equal(a.Id, b.Id, c.Id);
    }

    [Fact]
    public void A_loop_that_arrives_through_sync_does_not_crash_the_forecast()
    {
        var (a, b) = (T("A"), T("B"));
        var g = new TaskGraph([a, b], [L(a, b), L(b, a)]);

        g.HasCycle().Should().BeTrue();
        var f = Engine.Forecast(g);
        f.Keys.Should().BeEquivalentTo([a.Id, b.Id]);
        FluentActions.Invoking(() => ImpactEngine.CriticalPath(f)).Should().NotThrow();
    }

    [Fact]
    public void Deleted_links_and_tasks_are_ignored()
    {
        var (a, b) = (T("A"), T("B"));
        var link = L(a, b);
        link.Delete(_clock.UtcNow);
        new TaskGraph([a, b], [link]).Downstream(a.Id).Should().BeEmpty();
    }

    private TaskItem T(string title, int? dueInDays = null, int? effort = null)
    {
        var t = TaskItem.Create(title, _clock.UtcNow);   // no effort: defaults to one day
        t.EffortMinutes = effort;
        if (dueInDays is { } d) t.DueAt = Today.AddDays(d);
        return t;
    }

    private TaskLink L(TaskItem from, TaskItem to, LinkType type = LinkType.Blocks, int lag = 0) =>
        TaskLink.Create(from.Id, to.Id, type, _clock.UtcNow, lag);
}
