using WorkOS.Core.Tasks.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Tasks;

public partial class TaskDetailPage : ViewModelPage<TaskDetailViewModel>
{
    public TaskDetailPage(TaskDetailViewModel vm) : base(vm) => InitializeComponent();
}
