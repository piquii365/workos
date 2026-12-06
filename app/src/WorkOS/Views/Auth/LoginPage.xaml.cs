using WorkOS.Core.Auth.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Auth;

public partial class LoginPage : ViewModelPage<LoginViewModel>
{
    public LoginPage(LoginViewModel vm) : base(vm) => InitializeComponent();
}
