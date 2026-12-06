using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Sync.Logic;

namespace WorkOS;

public partial class App : Application
{
    private static readonly TimeSpan SyncEvery = TimeSpan.FromMinutes(15);
    private readonly SyncService _sync;
    private readonly ITokenStore _tokens;
    private readonly ILogger<App> _log;
    private readonly IServiceProvider _services;

    public App(SyncService sync, ITokenStore tokens, ISessionEvents session, ILogger<App> log, IServiceProvider services)
    {
        InitializeComponent();
        (_sync, _tokens, _log, _services) = (sync, tokens, log, services);
        session.Expired += (_, _) => MainThread.BeginInvokeOnMainThread(async () => await Shell.Current.GoToAsync(Routes.Login));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_services.GetRequiredService<AppShell>());

        window.Created += async (_, _) =>
        {
            var signedIn = !string.IsNullOrEmpty(await _tokens.GetAsync());
            await Shell.Current.GoToAsync(signedIn ? Routes.Today : Routes.Login);
            _ = SafeSyncAsync();

            var timer = Dispatcher.CreateTimer();
            timer.Interval = SyncEvery;
            timer.Tick += (_, _) => _ = SafeSyncAsync();
            timer.Start();
        };
        window.Resumed += (_, _) => _ = SafeSyncAsync();
        Connectivity.ConnectivityChanged += (_, e) =>
        {
            if (e.NetworkAccess == NetworkAccess.Internet) _ = SafeSyncAsync();
        };
        return window;
    }

    private async Task SafeSyncAsync()
    {
        try { await _sync.SyncAsync(); }
        catch (Exception ex) { _log.LogError(ex, "Sync failed"); }   // add Sentry here before release
    }
}
