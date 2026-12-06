using WorkOS.Core.Today.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Today;

public partial class TodayPage : ViewModelPage<TodayViewModel>
{
    public TodayPage(TodayViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
