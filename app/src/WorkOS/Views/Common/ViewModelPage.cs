using WorkOS.Core.Shared.ViewModels;

namespace WorkOS.Views.Common;

/// <summary>
/// Every page derives from this. It binds the ViewModel and forwards Shell navigation arguments
/// (IQueryAttributable, a MAUI type Core can't see) to the ViewModel's <see cref="INavigationTarget"/>.
/// </summary>
public abstract class ViewModelPage<TViewModel> : ContentPage, IQueryAttributable
    where TViewModel : BaseViewModel
{
    protected TViewModel ViewModel { get; }

    protected ViewModelPage(TViewModel vm)
    {
        ViewModel = vm;
        BindingContext = vm;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        try
        {
            if (ViewModel is INavigationTarget target) await target.OnNavigatedToAsync(query);
        }
        catch (Exception ex)
        {
            // async void: an exception here would crash the app with no context
            System.Diagnostics.Debug.WriteLine(ex);
            throw;
        }
    }
}
