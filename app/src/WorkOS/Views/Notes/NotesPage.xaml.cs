using WorkOS.Core.Notes.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Notes;

public partial class NotesPage : ViewModelPage<NotesViewModel>
{
    public NotesPage(NotesViewModel vm) : base(vm) => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }
}
