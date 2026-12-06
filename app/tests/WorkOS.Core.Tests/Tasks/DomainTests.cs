namespace WorkOS.Core.Tests.Tasks;

public class DomainTests
{
    private static readonly DateTime Now = Dates.Monday0600Utc;

    [Fact]
    public void A_task_needs_a_title() =>
        FluentActions.Invoking(() => TaskItem.Create("  ", Now)).Should().Throw<DomainException>();

    [Fact]
    public void Create_trims_and_stamps()
    {
        var t = TaskItem.Create("  Write report ", Now);
        t.Title.Should().Be("Write report");
        t.CreatedAt.Should().Be(Now);
        t.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void Starting_a_done_task_is_refused()
    {
        var t = TaskItem.Create("A", Now);
        t.Complete(Now);
        FluentActions.Invoking(() => t.Start(Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Reopen_clears_done_time()
    {
        var t = TaskItem.Create("A", Now);
        t.Complete(Now);
        t.Reopen(Now.AddHours(1));
        t.IsDone.Should().BeFalse();
        t.DoneAt.Should().BeNull();
    }

    [Fact]
    public void Reschedule_returns_the_old_date()
    {
        var t = TaskItem.Create("A", Now);
        t.DueAt = Now.AddDays(1);
        t.Reschedule(Now.AddDays(3), Now).Should().Be(Now.AddDays(1));
        t.DueAt.Should().Be(Now.AddDays(3));
    }

    [Fact]
    public void Overdue_only_when_open_and_past_due()
    {
        var t = TaskItem.Create("A", Now);
        t.DueAt = Now.AddHours(-1);
        t.IsOverdue(Now).Should().BeTrue();
        t.Complete(Now);
        t.IsOverdue(Now).Should().BeFalse();
    }

    [Fact]
    public void A_task_cant_depend_on_itself()
    {
        var id = Guid.NewGuid();
        FluentActions.Invoking(() => TaskLink.Create(id, id, LinkType.Blocks, Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Negative_lag_is_refused() =>
        FluentActions.Invoking(() => TaskLink.Create(Guid.NewGuid(), Guid.NewGuid(), LinkType.Blocks, Now, -1))
            .Should().Throw<DomainException>();

    [Fact]
    public void Related_links_dont_affect_the_schedule() =>
        TaskLink.Create(Guid.NewGuid(), Guid.NewGuid(), LinkType.Related, Now).AffectsSchedule.Should().BeFalse();

    [Fact]
    public void Renegotiating_a_promise_needs_a_note()
    {
        var c = Commitment.Create("Tendai", "Send figures", Now, Now.AddDays(1));
        FluentActions.Invoking(() => c.Renegotiate(Now.AddDays(3), " ", Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void A_kept_promise_cant_be_broken()
    {
        var c = Commitment.Create("Tendai", "Send figures", Now);
        c.Keep(Now);
        FluentActions.Invoking(() => c.Break(Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void A_note_item_can_only_be_decided_once()
    {
        var i = new NoteItem { Text = "x" };
        i.File(Now);
        FluentActions.Invoking(() => i.Dismiss(Now)).Should().Throw<DomainException>();
        i.Status.Should().Be(NoteItemStatus.Filed);
    }

    [Fact]
    public void Refused_resolution_leaves_the_item_untouched()
    {
        var i = new NoteItem { Text = "x" };
        i.File(Now);
        var other = Guid.NewGuid();
        FluentActions.Invoking(() => i.ResolveAsTask(other, Now)).Should().Throw<DomainException>();
        i.TaskId.Should().BeNull();
    }

    [Fact]
    public void Resolving_takes_the_item_off_the_ladder()
    {
        var i = new NoteItem { Text = "x", FollowUpAt = Now.AddHours(2) };
        i.ResolveAsTask(Guid.NewGuid(), Now);
        i.FollowUpAt.Should().BeNull();
        i.ResolvedAt.Should().Be(Now);
    }

    [Fact]
    public void Voice_capture_needs_upload_until_marked()
    {
        var c = Capture.FromAudio("/x.wav", Now);
        c.NeedsAudioUpload.Should().BeTrue();
        c.AudioUploaded = true;
        c.NeedsAudioUpload.Should().BeFalse();
    }

    [Fact]
    public void Time_entry_stops_once()
    {
        var e = TimeEntry.Begin(null, Now);
        e.Stop(Now.AddMinutes(30));
        e.Stop(Now.AddMinutes(90));
        e.Duration(Now.AddHours(5)).Should().Be(TimeSpan.FromMinutes(30));
    }
}
