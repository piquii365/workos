using WorkOS.Core.Projects.Interfaces;
using WorkOS.Core.Shared.Dal;

namespace WorkOS.Core.Projects.Dal;

public class SpaceRepository(AppDatabase db) : Repository<Space>(db), ISpaceRepository;

public class ProjectRepository(AppDatabase db) : Repository<Project>(db), IProjectRepository
{
    public async Task<List<Project>> GetActiveAsync() =>
        Utc(await (await Db).Table<Project>()
            .Where(p => p.DeletedAt == null && p.Status == ProjectStatus.Active).OrderBy(p => p.Name).ToListAsync());
}
