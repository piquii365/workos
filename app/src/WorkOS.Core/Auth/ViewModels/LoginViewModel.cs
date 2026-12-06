using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkOS.Core.Auth.Logic;
using WorkOS.Core.Shared.ViewModels;
using WorkOS.Core.Sync.Logic;

namespace WorkOS.Core.Auth.ViewModels;

public partial class LoginViewModel(AuthService auth, SyncService sync, INavigator nav) : BaseViewModel
{
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Email { get; set; } = "";

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Password { get; set; } = "";

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private Task SignInAsync() => RunAsync(async () =>
    {
        await auth.SignInAsync(Email, Password);
        Password = "";
        await nav.GoToAsync(Routes.Today);
        _ = sync.SyncAsync().ContinueWith(t => _ = t.Exception, TaskScheduler.Default);   // first sync in the background
    });

    private bool CanSignIn() => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrEmpty(Password);
}
