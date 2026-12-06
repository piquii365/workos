namespace WorkOS.Core.Projects.Entities;

public class Space : Entity
{
    public string Name { get; set; } = "";
    public string ColorHex { get; set; } = "#4F6BED";
    public int SortOrder { get; set; }

    public static Space Create(string name, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("A space needs a name.");
        var s = new Space { Name = name.Trim() };
        s.Stamp(now);
        return s;
    }
}
