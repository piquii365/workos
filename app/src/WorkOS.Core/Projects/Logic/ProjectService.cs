using WorkOS.Core.Projects.Interfaces;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Projects.Logic;

public class ProjectService(IProjectRepository projects, ISpaceRepository spaces, IClock clock)
{
    public Task<List<Project>> GetActiveAsync() => projects.GetActiveAsync();
    public Task<List<Space>> GetSpacesAsync() => spaces.GetAllAsync();

    public async Task<Project> CreateAsync(string name, Guid? spaceId = null, DateTime? deadline = null)
    {
        var p = Project.Create(name, clock.UtcNow, spaceId, deadline);
        await projects.SaveAsync(p);
        return p;
    }

    public async Task SetStatusAsync(Guid id, ProjectStatus status)
    {
        var p = await projects.GetAsync(id) ?? throw new DomainException("That project no longer exists.");
        p.SetStatus(status, clock.UtcNow);
        await projects.SaveAsync(p);
    }

    public async Task<Space> CreateSpaceAsync(string name)
    {
        var s = Space.Create(name, clock.UtcNow);
        s.SortOrder = (await spaces.GetAllAsync()).Count;
        await spaces.SaveAsync(s);
        return s;
    }
}
