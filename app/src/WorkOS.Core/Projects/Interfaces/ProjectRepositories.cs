using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Projects.Interfaces;

public interface ISpaceRepository : IRepository<Space>;

public interface IProjectRepository : IRepository<Project>
{
    Task<List<Project>> GetActiveAsync();
}
