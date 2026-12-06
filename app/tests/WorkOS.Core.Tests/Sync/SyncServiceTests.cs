using NSubstitute;
using NSubstitute.ExceptionExtensions;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Sync.Interfaces;
using WorkOS.Core.Sync.Logic;

namespace WorkOS.Core.Tests.Sync;

public sealed class SyncServiceTests : IAsyncLifetime
{
    private readonly Harness _h = new();
    private readonly IApiGateway _api = Substitute.For<IApiGateway>();
    private readonly ITokenStore _tokens = Substitute.For<ITokenStore>();
    private SyncService _sync = null!;

    public Task InitializeAsync()
    {
        _tokens.GetAsync().Returns("token");
        _api.PullAsync(Arg.Any<long?>(), Arg.Any<CancellationToken>()).Returns(new SyncPullResponseDto { Cursor = 5 });
        _sync = new SyncService(_h.SyncStore, _api, _tokens, _h.Captures, _h.Reminders, _h.Clock);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _sync.Dispose();
        await _h.DisposeAsync();
    }

    [Fact]
    public async Task Pushes_before_uploading_audio_then_pulls()
    {
        var c = Capture.FromAudio("/voice/a.wav", _h.Clock.UtcNow);
        await _h.Captures.SaveAsync(c);

        await _sync.SyncAsync();

        Received.InOrder(() =>
        {
            _api.PushAsync(Arg.Is<SyncBatchDto>(b => b.Captures.Count == 1), Arg.Any<CancellationToken>());
            _api.UploadAudioAsync(c.Id, "/voice/a.wav", Arg.Any<CancellationToken>());
            _api.PullAsync(null, Arg.Any<CancellationToken>());
        });
        (await _h.Captures.GetPendingAudioAsync()).Should().BeEmpty();
        (await _h.SyncStore.GetCursorAsync()).Should().Be(5);
        _sync.Status.Should().Be(SyncStatus.Idle);
    }

    [Fact]
    public async Task Nothing_to_push_skips_the_push()
    {
        await _sync.SyncAsync();
        await _api.DidNotReceive().PushAsync(Arg.Any<SyncBatchDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_next_pull_sends_the_saved_cursor()
    {
        await _sync.SyncAsync();
        await _sync.SyncAsync();
        await _api.Received().PullAsync(5, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Offline_keeps_local_changes_queued()
    {
        await _h.Tasks.SaveAsync(TaskItem.Create("A", _h.Clock.UtcNow));
        _api.PushAsync(Arg.Any<SyncBatchDto>(), Arg.Any<CancellationToken>()).ThrowsAsync(new OfflineException("down"));

        await _sync.SyncAsync();

        _sync.Status.Should().Be(SyncStatus.Offline);
        (await _h.OutboxCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Signed_out_does_not_call_the_server()
    {
        _tokens.GetAsync().Returns((string?)null);
        await _sync.SyncAsync();
        _sync.Status.Should().Be(SyncStatus.SignedOut);
        await _api.DidNotReceive().PullAsync(Arg.Any<long?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_server_error_is_reported_and_rethrown()
    {
        _api.PullAsync(Arg.Any<long?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ApiException(500, "boom"));
        await FluentActions.Awaiting(() => _sync.SyncAsync()).Should().ThrowAsync<ApiException>();
        _sync.Status.Should().Be(SyncStatus.Error);
        _sync.LastError.Should().Be("boom");
    }
}
