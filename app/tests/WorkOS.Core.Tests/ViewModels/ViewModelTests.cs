using CommunityToolkit.Mvvm.Messaging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Inbox.Logic;
using WorkOS.Core.Inbox.ViewModels;
using WorkOS.Core.Notes.Logic;
using WorkOS.Core.Notes.ViewModels;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Sync.Interfaces;
using WorkOS.Core.Sync.Logic;
using WorkOS.Core.Tasks.Logic;
using WorkOS.Core.Tasks.ViewModels;

namespace WorkOS.Core.Tests.ViewModels;

public sealed class ViewModelTests : IAsyncLifetime
{
    private readonly Harness _h = new();
    private readonly INavigator _nav = Substitute.For<INavigator>();
    private readonly IMessenger _messenger = new WeakReferenceMessenger();

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _h.DisposeAsync();

    [Fact]
    public async Task Add_is_disabled_while_the_title_is_empty_and_adds_a_row()
    {
        var vm = new TasksViewModel(_h.TaskService, _nav, _h.Clock, _messenger);
        vm.AddCommand.CanExecute(null).Should().BeFalse();

        vm.NewTitle = "Call the bank";
        vm.AddCommand.CanExecute(null).Should().BeTrue();
        await vm.AddCommand.ExecuteAsync(null);

        vm.NewTitle.Should().BeEmpty();
        vm.Rows.Should().ContainSingle(r => r.Title == "Call the bank");
    }

    [Fact]
    public async Task Completing_a_row_removes_it()
    {
        await _h.TaskService.CreateAsync("A");
        var vm = new TasksViewModel(_h.TaskService, _nav, _h.Clock, _messenger);
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.CompleteCommand.ExecuteAsync(vm.Rows[0]);

        vm.Rows.Should().BeEmpty();
    }

    [Fact]
    public async Task Finishing_a_note_with_items_goes_to_triage()
    {
        var vm = new NoteEditorViewModel(_h.NoteService, _nav, _messenger);
        await vm.OnNavigatedToAsync(new Dictionary<string, object> { [Routes.NoteKindArg] = NoteKind.Meeting });
        vm.Body = "[] send the deck";

        await vm.FinishCommand.ExecuteAsync(null);

        await _nav.Received().GoToAsync(Routes.Triage, Arg.Is<IDictionary<string, object>>(d => d.ContainsKey(Routes.NoteIdArg)));
        vm.Dispose();
    }

    [Fact]
    public async Task Autosave_writes_the_body_after_a_pause()
    {
        var vm = new NoteEditorViewModel(_h.NoteService, _nav, _messenger);
        await vm.OnNavigatedToAsync(new Dictionary<string, object>());
        vm.Body = "draft";
        await Task.Delay(NoteEditorViewModel.AutosaveDelay + TimeSpan.FromMilliseconds(500));

        var recent = await _h.NoteService.GetRecentAsync();
        recent.Single().Body.Should().Be("draft");
        vm.Dispose();
    }

    [Fact]
    public async Task Offline_confirm_shows_the_offline_message_and_keeps_the_card()
    {
        var api = Substitute.For<IApiGateway>();
        api.ConfirmCaptureAsync(Arg.Any<Guid>(), Arg.Any<WorkOS.Core.Inbox.Dto.ConfirmCaptureRequestDto>(), Arg.Any<CancellationToken>())
           .ThrowsAsync(new OfflineException("down"));
        var captures = new CaptureService(_h.Captures, Substitute.For<IAudioRecorder>(), api, _h.Clock);
        var c = Capture.FromText("call bank", _h.Clock.UtcNow);
        c.SuggestionsJson = """{"items":[{"kind":"task","title":"Call bank"}]}""";
        c.Status = CaptureStatus.Processed;
        await _h.Captures.SaveAsync(c);

        var tokens = Substitute.For<ITokenStore>();
        using var sync = new SyncService(_h.SyncStore, api, tokens, _h.Captures, _h.Reminders, _h.Clock);
        var vm = new InboxViewModel(captures, sync, _messenger);
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.ConfirmCommand.ExecuteAsync(vm.Cards[0]);

        vm.Message.Should().StartWith("You're offline");
        vm.Cards.Should().ContainSingle().Which.Notice.Should().Be("Will confirm when you're back online.");
    }

    [Fact]
    public async Task A_broken_rule_becomes_a_message_not_a_crash()
    {
        var t = await _h.TaskService.CreateAsync("A");
        var vm = new TaskDetailViewModel(_h.TaskService, new ImpactQueries(_h.Recorder, _h.Engine, _h.Clock), _nav, _messenger);
        await vm.OnNavigatedToAsync(new Dictionary<string, object> { [Routes.TaskIdArg] = t.Id });

        await vm.RescheduleCommand.ExecuteAsync(null);        // no reason given

        vm.Message.Should().Contain("Say why");
        await _nav.DidNotReceive().BackAsync();
    }
}
