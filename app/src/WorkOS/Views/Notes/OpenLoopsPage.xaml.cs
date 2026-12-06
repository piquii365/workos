using WorkOS.Core.Notes.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Notes;

public partial class OpenLoopsPage : ViewModelPage<OpenLoopsViewModel>
{
    public OpenLoopsPage(OpenLoopsViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
