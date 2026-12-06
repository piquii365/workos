using WorkOS.Core.Shared.ViewModels;
using WorkOS.Views.Notes;
using WorkOS.Views.Promises;
using WorkOS.Views.Tasks;

namespace WorkOS;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(Routes.TaskDetail, typeof(TaskDetailPage));
        Routing.RegisterRoute(Routes.NoteEditor, typeof(NoteEditorPage));
        Routing.RegisterRoute(Routes.Triage, typeof(TriagePage));
        Routing.RegisterRoute(Routes.Promises, typeof(PromisesPage));
        Routing.RegisterRoute(Routes.OpenLoops, typeof(OpenLoopsPage));
    }
}
