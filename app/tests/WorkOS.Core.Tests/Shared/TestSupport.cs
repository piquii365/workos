using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Tests.Shared;

public sealed class FakeClock(DateTime utcNow, string zone = "Africa/Harare") : IClock
{
    public DateTime UtcNow { get; set; } = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    public TimeZoneInfo LocalZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(zone);
    public void Advance(TimeSpan by) => UtcNow += by;
}

/// <summary>A real SQLite file in a temp folder, deleted afterwards.</summary>
public sealed class TempDatabase : IAppPaths, IAsyncDisposable
{
    public TempDatabase()
    {
        DataDirectory = Path.Combine(Path.GetTempPath(), "workos-tests", Guid.NewGuid().ToString("N"));
        Database = new AppDatabase(this);
    }

    public string DataDirectory { get; }
    public AppDatabase Database { get; }

    public async ValueTask DisposeAsync()
    {
        await Database.DisposeAsync();
        try { Directory.Delete(DataDirectory, recursive: true); } catch (IOException) { }
    }
}

public static class Dates
{
    // Monday 7 Dec 2026, 08:00 in Harare (UTC+2)
    public static readonly DateTime Monday0600Utc = new(2026, 12, 7, 6, 0, 0, DateTimeKind.Utc);
}
