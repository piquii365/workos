using CommunityToolkit.Maui;
using CommunityToolkit.Mvvm.Messaging;
using Plugin.LocalNotification;
using Plugin.Maui.Audio;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Auth.Logic;
using WorkOS.Core.Auth.ViewModels;
using WorkOS.Core.Graph.Logic;
using WorkOS.Core.Graph.ViewModels;
using WorkOS.Core.Inbox.Dal;
using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Inbox.Logic;
using WorkOS.Core.Inbox.ViewModels;
using WorkOS.Core.Notes.Dal;
using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Notes.Logic;
using WorkOS.Core.Notes.ViewModels;
using WorkOS.Core.Projects.Dal;
using WorkOS.Core.Projects.Interfaces;
using WorkOS.Core.Projects.Logic;
using WorkOS.Core.Promises.Dal;
using WorkOS.Core.Promises.Interfaces;
using WorkOS.Core.Promises.Logic;
using WorkOS.Core.Promises.ViewModels;
using WorkOS.Core.Reminders.Interfaces;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Sync.Dal;
using WorkOS.Core.Sync.Interfaces;
using WorkOS.Core.Sync.Logic;
using WorkOS.Core.Tasks.Dal;
using WorkOS.Core.Tasks.Interfaces;
using WorkOS.Core.Tasks.Logic;
using WorkOS.Core.Tasks.ViewModels;
using WorkOS.Core.Time.Dal;
using WorkOS.Core.Time.Interfaces;
using WorkOS.Core.Time.Logic;
using WorkOS.Core.Today.Logic;
using WorkOS.Core.Today.ViewModels;
using WorkOS.Platform;
using WorkOS.Views.Auth;
using WorkOS.Views.Graph;
using WorkOS.Views.Inbox;
using WorkOS.Views.Notes;
using WorkOS.Views.Promises;
using WorkOS.Views.Tasks;
using WorkOS.Views.Today;

namespace WorkOS;

/// <summary>
/// The composition root: the only place that knows every concrete class. Grouped by feature,
/// so each feature's Dal, Logic and ViewModels are wired in one block.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseLocalNotification()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services
            .AddPlatform()
            .AddShared()
            .AddTasks()
            .AddProjects()
            .AddPromises()
            .AddNotes()
            .AddInbox()
            .AddTime()
            .AddGraph()
            .AddToday()
            .AddAuthAndSync();

        return builder.Build();
    }

    private static IServiceCollection AddPlatform(this IServiceCollection s) => s
        .AddSingleton(AudioManager.Current)
        .AddSingleton<IAppPaths, MauiAppPaths>()
        .AddSingleton<ITokenStore, SecureTokenStore>()
        .AddSingleton<IDeviceIdentity, MauiDeviceIdentity>()
        .AddSingleton<WorkOS.Core.Inbox.Interfaces.IAudioRecorder, AudioRecorder>()
        .AddSingleton<IReminderScheduler, ReminderScheduler>()
        .AddSingleton<INavigator, ShellNavigator>()
        .AddSingleton<AppShell>();

    private static IServiceCollection AddShared(this IServiceCollection s) => s
        .AddSingleton<IClock, SystemClock>()
        .AddSingleton<IMessenger>(WeakReferenceMessenger.Default)
        .AddSingleton<AppDatabase>()
        .AddSingleton<ReminderPlanner>();

    private static IServiceCollection AddTasks(this IServiceCollection s) => s
        .AddSingleton<ITaskRepository, TaskRepository>()
        .AddSingleton<ITaskLinkRepository, TaskLinkRepository>()
        .AddSingleton<ITaskEventRepository, TaskEventRepository>()
        .AddSingleton(new PlanningSettings())
        .AddSingleton<CapacityGuard>()
        .AddSingleton<ImpactEngine>()
        .AddSingleton<ImpactRecorder>()
        .AddSingleton<ImpactQueries>()
        .AddSingleton<TaskService>()
        // Transient: every visit to a screen starts with a fresh ViewModel
        .AddTransient<TasksViewModel>().AddTransient<TasksPage>()
        .AddTransient<TaskDetailViewModel>().AddTransient<TaskDetailPage>();

    private static IServiceCollection AddProjects(this IServiceCollection s) => s
        .AddSingleton<ISpaceRepository, SpaceRepository>()
        .AddSingleton<IProjectRepository, ProjectRepository>()
        .AddSingleton<ProjectService>();

    private static IServiceCollection AddPromises(this IServiceCollection s) => s
        .AddSingleton<ICommitmentRepository, CommitmentRepository>()
        .AddSingleton<CommitmentService>()
        .AddTransient<PromisesViewModel>().AddTransient<PromisesPage>();

    private static IServiceCollection AddNotes(this IServiceCollection s) => s
        .AddSingleton<INoteRepository, NoteRepository>()
        .AddSingleton<INoteItemRepository, NoteItemRepository>()
        .AddSingleton(new FollowUpSettings())
        .AddSingleton<FollowUpPlanner>()
        .AddSingleton<FollowUpService>()
        .AddSingleton<NoteService>()
        .AddSingleton<INoteQueries, NoteQueries>()
        .AddTransient<NotesViewModel>().AddTransient<NotesPage>()
        .AddTransient<NoteEditorViewModel>().AddTransient<NoteEditorPage>()
        .AddTransient<TriageViewModel>().AddTransient<TriagePage>()
        .AddTransient<OpenLoopsViewModel>().AddTransient<OpenLoopsPage>();

    private static IServiceCollection AddInbox(this IServiceCollection s) => s
        .AddSingleton<ICaptureRepository, CaptureRepository>()
        .AddSingleton<CaptureService>()
        .AddTransient<InboxViewModel>().AddTransient<InboxPage>();

    private static IServiceCollection AddTime(this IServiceCollection s) => s
        .AddSingleton<ITimeEntryRepository, TimeEntryRepository>()
        .AddSingleton<TimeService>();

    private static IServiceCollection AddGraph(this IServiceCollection s) => s
        .AddSingleton<GraphService>()
        .AddTransient<GraphViewModel>().AddTransient<GraphPage>();

    private static IServiceCollection AddToday(this IServiceCollection s) => s
        .AddSingleton<TodayService>()
        .AddTransient<TodayViewModel>().AddTransient<TodayPage>();

    private static IServiceCollection AddAuthAndSync(this IServiceCollection s)
    {
        s.AddSingleton<ISessionEvents, SessionEvents>();
        s.AddSingleton<AuthService>();
        s.AddTransient<LoginViewModel>().AddTransient<LoginPage>();

        s.AddSingleton<ISyncStore, SyncStore>();
        s.AddSingleton<SyncService>();
        s.AddTransient<AuthHandler>();
        s.AddHttpClient<IApiGateway, ApiGateway>(c =>
        {
            c.BaseAddress = new Uri(AppConfig.ApiBaseUrl);   // must end with "/"
            c.Timeout = TimeSpan.FromSeconds(30);
        }).AddHttpMessageHandler<AuthHandler>();
        return s;
    }
}
