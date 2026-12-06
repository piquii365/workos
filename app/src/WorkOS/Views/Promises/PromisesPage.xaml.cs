using WorkOS.Core.Promises.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Promises;

public partial class PromisesPage : ViewModelPage<PromisesViewModel>
{
    public PromisesPage(PromisesViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
