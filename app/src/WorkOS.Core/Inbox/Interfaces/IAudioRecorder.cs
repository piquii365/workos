namespace WorkOS.Core.Inbox.Interfaces;

public interface IAudioRecorder
{
    Task<bool> RequestPermissionAsync();
    Task StartAsync();
    Task<string> StopAsync();                 // returns the saved file path
}
