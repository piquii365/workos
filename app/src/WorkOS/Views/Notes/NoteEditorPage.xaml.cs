using WorkOS.Core.Notes.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Notes;

public partial class NoteEditorPage : ViewModelPage<NoteEditorViewModel>
{
    public NoteEditorPage(NoteEditorViewModel vm) : base(vm) => InitializeComponent();
}
