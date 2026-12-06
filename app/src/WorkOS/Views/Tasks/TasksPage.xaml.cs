using WorkOS.Core.Tasks.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Tasks;

public partial class TasksPage : ViewModelPage<TasksViewModel>
{
    public TasksPage(TasksViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
