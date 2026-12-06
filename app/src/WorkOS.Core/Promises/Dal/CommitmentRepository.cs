using WorkOS.Core.Promises.Interfaces;
using WorkOS.Core.Shared.Dal;

namespace WorkOS.Core.Promises.Dal;

public class CommitmentRepository(AppDatabase db) : Repository<Commitment>(db), ICommitmentRepository
{
    public async Task<List<Commitment>> GetOpenAsync() =>
        Utc(await (await Db).Table<Commitment>()
            .Where(c => c.DeletedAt == null && c.Status == CommitmentStatus.Open).ToListAsync())
            .OrderBy(c => c.DueAt is null).ThenBy(c => c.DueAt).ToList();
}
