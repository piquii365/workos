namespace WorkOS.Core.Projects.Entities;

public class Project : Entity
{
    public Guid? SpaceId { get; set; }
    public string Name { get; set; } = "";
    public DateTime? Deadline { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    public bool IsActive => !IsDeleted && Status == ProjectStatus.Active;

    public static Project Create(string name, DateTime now, Guid? spaceId = null, DateTime? deadline = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("A project needs a name.");
        var p = new Project { Name = name.Trim(), SpaceId = spaceId, Deadline = deadline };
        p.Stamp(now);
        return p;
    }

    public void SetStatus(ProjectStatus status, DateTime now)
    {
        Status = status;
        Stamp(now);
    }
}
