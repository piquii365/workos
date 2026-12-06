using WorkOS.Core.Inbox.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Inbox;

public partial class InboxPage : ViewModelPage<InboxViewModel>
{
    public InboxPage(InboxViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
