using System.Text.Json;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Shared.Dto;
using WorkOS.Core.Sync.Dto;

namespace WorkOS.Core.Tests.Sync;

/// <summary>
/// Reads a pull response the Laravel API actually produced (api: SyncService::pull). If either side renames a
/// field or changes a date format, regenerate the fixture and this fails first.
/// </summary>
public class LaravelContractTests
{
    private static SyncPullResponseDto Load() =>
        JsonSerializer.Deserialize<SyncPullResponseDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sync", "Fixtures", "laravel-pull.json")), ContractJson.Api)!;

    [Fact]
    public void Pull_reads_cursor_rows_and_microsecond_utc_times()
    {
        var pull = Load();

        pull.Cursor.Should().Be(3);
        var task = pull.Tasks.Should().ContainSingle().Subject;
        task.Id.Should().Be(Guid.Parse("11111111-1111-4111-8111-111111111111"));
        task.Status.Should().Be(TaskStatus.Open);
        task.EffortMinutes.Should().Be(90);
        task.DueAt.Should().Be(new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc));
        task.DueAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        task.UpdatedAt.Should().Be(new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc).AddTicks(1234560));
        pull.Notes.Should().ContainSingle().Which.Body.Should().Be("  [] indented action\n");
        pull.Spaces.Should().BeEmpty();
    }

    [Fact]
    public void Server_suggestions_parse_on_the_device()
    {
        var dto = Load().Captures.Should().ContainSingle().Subject;
        var capture = dto.ApplyTo(null);

        var suggestions = capture.ParseSuggestions();

        capture.Status.Should().Be(CaptureStatus.Processed);
        suggestions!.Items.Should().ContainSingle().Which.Due.Should().Be(new DateTime(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc));
    }
}
