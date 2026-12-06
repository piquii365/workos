using System.Security.Cryptography;
using System.Text;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using WorkOS.Core.Auth.Interfaces;
using WorkOS.Core.Inbox.Interfaces;
using WorkOS.Core.Reminders.Interfaces;
using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Shared.ViewModels;

namespace WorkOS.Platform;

public class MauiAppPaths : IAppPaths
{
    public string DataDirectory => FileSystem.AppDataDirectory;
}

public class SecureTokenStore : ITokenStore
{
    private const string Key = "api_token";
    public Task<string?> GetAsync() => SecureStorage.Default.GetAsync(Key);
    public Task SetAsync(string token) => SecureStorage.Default.SetAsync(Key, token);
    public void Clear() => SecureStorage.Default.Remove(Key);
}

public class MauiDeviceIdentity : IDeviceIdentity
{
    public string DeviceName => $"{DeviceInfo.Current.Name} ({DeviceInfo.Current.Platform})";
}

public class AudioRecorder(Plugin.Maui.Audio.IAudioManager audio) : IAudioRecorder
{
    private Plugin.Maui.Audio.IAudioRecorder? _rec;

    public async Task<bool> RequestPermissionAsync() =>
        await Permissions.RequestAsync<Permissions.Microphone>() == PermissionStatus.Granted;

    public async Task StartAsync()
    {
        _rec = audio.CreateRecorder();
        await _rec.StartAsync();
    }

    public async Task<string> StopAsync()
    {
        if (_rec is null) throw new InvalidOperationException("Recording was never started.");
        var source = await _rec.StopAsync();
        // Data directory, not cache: Android may clear the cache before the upload happens
        var path = Path.Combine(FileSystem.AppDataDirectory, "voice", $"{Guid.NewGuid()}.wav");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var input = source.GetAudioStream();
        await using var output = File.Create(path);
        await input.CopyToAsync(output);
        _rec = null;
        return path;
    }
}

public class ReminderScheduler : IReminderScheduler
{
    public Task<bool> RequestPermissionAsync() => LocalNotificationCenter.Current.RequestNotificationPermission();

    public Task ScheduleAsync(string key, string title, string body, DateTime whenUtc, string? deepLink = null) =>
        LocalNotificationCenter.Current.Show(new NotificationRequest
        {
            NotificationId = IdFor(key),
            Title = title,
            Description = body,
            ReturningData = deepLink ?? "",
            Schedule = new NotificationRequestSchedule { NotifyTime = DateTime.SpecifyKind(whenUtc, DateTimeKind.Utc).ToLocalTime() }
        });

    public void Cancel(string key) => LocalNotificationCenter.Current.Cancel(IdFor(key));

    // Same key -> same id, every launch, so rescheduling replaces the old reminder.
    // (string.GetHashCode changes per process, which would leave old reminders uncancellable.)
    internal static int IdFor(string key) =>
        BitConverter.ToInt32(MD5.HashData(Encoding.UTF8.GetBytes(key)), 0) & 0x7FFFFFFF;
}

public class ShellNavigator : INavigator
{
    public Task GoToAsync(string route, IDictionary<string, object>? args = null) =>
        MainThread.InvokeOnMainThreadAsync(() =>
            args is null ? Shell.Current.GoToAsync(route) : Shell.Current.GoToAsync(route, args));

    public Task BackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));
}
