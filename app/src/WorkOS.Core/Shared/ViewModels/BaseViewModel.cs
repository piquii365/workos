using CommunityToolkit.Mvvm.ComponentModel;
using WorkOS.Core.Sync.Interfaces;

namespace WorkOS.Core.Shared.ViewModels;

public interface INavigator
{
    Task GoToAsync(string route, IDictionary<string, object>? args = null);
    Task BackAsync();
}

/// <summary>Pages call this after navigation; replaces MAUI's IQueryAttributable so Core stays MAUI-free.</summary>
public interface INavigationTarget
{
    Task OnNavigatedToAsync(IDictionary<string, object> args);
}

/// <summary>Messages between screens (CommunityToolkit WeakReferenceMessenger).</summary>
public record DataChanged(string Area)
{
    public const string Tasks = "tasks";
    public const string Notes = "notes";
    public const string Promises = "promises";
    public const string Inbox = "inbox";
}

public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    /// <summary>Errors and gentle notices, shown at the top of the screen.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string? Message { get; set; }

    public bool IsNotBusy => !IsBusy;
    public bool HasMessage => !string.IsNullOrEmpty(Message);

    /// <summary>
    /// Runs one user action. Expected failures become a message; anything else is a bug and is left to crash
    /// loudly in development and reach error tracking in production.
    /// </summary>
    protected async Task RunAsync(Func<Task> work, bool allowWhileBusy = false)
    {
        if (IsBusy && !allowWhileBusy) return;
        try
        {
            IsBusy = true;
            Message = null;
            await work();
        }
        catch (OfflineException) { Message = "You're offline. This will finish when you reconnect."; }
        catch (ApiException ex) { Message = $"The server couldn't do that ({ex.StatusCode}). Try again later."; }
        catch (DomainException ex) { Message = ex.Message; }         // a rule was broken: say why
        finally { IsBusy = false; }
    }
}
