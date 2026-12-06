using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Promises.Interfaces;

public interface ICommitmentRepository : IRepository<Commitment>
{
    Task<List<Commitment>> GetOpenAsync();
}
