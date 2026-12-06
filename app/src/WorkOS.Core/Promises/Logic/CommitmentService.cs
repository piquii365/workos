using WorkOS.Core.Promises.Interfaces;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Promises.Logic;

public class CommitmentService(ICommitmentRepository repo, ReminderPlanner reminders, IClock clock)
{
    public Task<List<Commitment>> GetOpenAsync() => repo.GetOpenAsync();
    public Task<Commitment?> GetAsync(Guid id) => repo.GetAsync(id);

    public async Task<Commitment> CreateAsync(string person, string what, DateTime? due, string? source = null)
    {
        var c = Commitment.Create(person, what, clock.UtcNow, due, source);
        await repo.SaveAsync(c);
        await reminders.PlanForCommitmentAsync(c);
        return c;
    }

    public async Task KeepAsync(Guid id)
    {
        var c = await Require(id);
        c.Keep(clock.UtcNow);
        await repo.SaveAsync(c);
        reminders.CancelForCommitment(c.Id);
    }

    public async Task BreakAsync(Guid id)
    {
        var c = await Require(id);
        c.Break(clock.UtcNow);
        await repo.SaveAsync(c);
        reminders.CancelForCommitment(c.Id);
    }

    public async Task RenegotiateAsync(Guid id, DateTime newDue, string note)
    {
        var c = await Require(id);
        c.Renegotiate(newDue, note, clock.UtcNow);
        await repo.SaveAsync(c);
        await reminders.PlanForCommitmentAsync(c);
    }

    private async Task<Commitment> Require(Guid id) =>
        await repo.GetAsync(id) is { IsDeleted: false } c ? c : throw new DomainException("That promise no longer exists.");
}
