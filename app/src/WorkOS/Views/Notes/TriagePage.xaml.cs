using WorkOS.Core.Notes.ViewModels;
using WorkOS.Views.Common;

namespace WorkOS.Views.Notes;

public partial class TriagePage : ViewModelPage<TriageViewModel>
{
    public TriagePage(TriageViewModel vm) : base(vm) => InitializeComponent();
}
