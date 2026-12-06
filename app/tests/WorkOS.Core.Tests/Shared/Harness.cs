using NSubstitute;
using WorkOS.Core.Inbox.Dal;
using WorkOS.Core.Notes.Dal;
using WorkOS.Core.Notes.Logic;
using WorkOS.Core.Projects.Dal;
using WorkOS.Core.Promises.Dal;
using WorkOS.Core.Promises.Logic;
using WorkOS.Core.Reminders.Interfaces;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Sync.Dal;
using WorkOS.Core.Tasks.Dal;
using WorkOS.Core.Tasks.Logic;
using WorkOS.Core.Time.Dal;

namespace WorkOS.Core.Tests.Shared;

/// <summary>The real Logic and Dal over a temporary SQLite file, with fake platform ports.</summary>
public sealed class Harness : IAsyncDisposable
{
    private readonly TempDatabase _db = new();

    public Harness(DateTime? now = null)
    {
        Clock = new FakeClock(now ?? Dates.Monday0600Utc);
        var db = _db.Database;
        Tasks = new TaskRepository(db);
        Links = new TaskLinkRepository(db);
        Events = new TaskEventRepository(db);
        Commitments = new CommitmentRepository(db);
        Notes = new NoteRepository(db);
        NoteItems = new NoteItemRepository(db);
        Captures = new CaptureRepository(db);
        Projects = new ProjectRepository(db);
        Spaces = new SpaceRepository(db);
        TimeEntries = new TimeEntryRepository(db);
        SyncStore = new SyncStore(db);

        var settings = new PlanningSettings();
        Engine = new ImpactEngine(Clock, settings);
        Recorder = new ImpactRecorder(Tasks, Links, Events, Engine, Clock);
        Reminders = new ReminderPlanner(Scheduler, Tasks, Commitments, Notes, NoteItems, Clock);
        TaskService = new TaskService(Tasks, Links, Events, Recorder, Reminders, new CapacityGuard(settings), Clock);
        CommitmentService = new CommitmentService(Commitments, Reminders, Clock);
        FollowUps = new FollowUpPlanner(Clock, new FollowUpSettings());
        NoteService = new NoteService(Notes, NoteItems, TaskService, CommitmentService, FollowUps, Reminders, Clock);
    }

    public FakeClock Clock { get; }
    public IReminderScheduler Scheduler { get; } = Substitute.For<IReminderScheduler>();
    public TaskRepository Tasks { get; }
    public TaskLinkRepository Links { get; }
    public TaskEventRepository Events { get; }
    public CommitmentRepository Commitments { get; }
    public NoteRepository Notes { get; }
    public NoteItemRepository NoteItems { get; }
    public CaptureRepository Captures { get; }
    public ProjectRepository Projects { get; }
    public SpaceRepository Spaces { get; }
    public TimeEntryRepository TimeEntries { get; }
    public SyncStore SyncStore { get; }
    public ImpactEngine Engine { get; }
    public ImpactRecorder Recorder { get; }
    public ReminderPlanner Reminders { get; }
    public TaskService TaskService { get; }
    public CommitmentService CommitmentService { get; }
    public FollowUpPlanner FollowUps { get; }
    public NoteService NoteService { get; }

    public async Task<int> OutboxCountAsync() =>
        await (await _db.Database.GetAsync()).ExecuteScalarAsync<int>("SELECT COUNT(*) FROM OutboxEntry");

    public ValueTask DisposeAsync() => _db.DisposeAsync();
}
