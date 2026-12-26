using TransportManagement.App.Infrastructure;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public abstract class BaseModuleViewModel : ObservableObject
{
    private string _statusMessage = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    protected BaseModuleViewModel(SessionService session, string title)
    {
        Session = session;
        Title = title;
        RefreshCommand = new AsyncRelayCommand(LoadSafeAsync, onError: HandleException);
    }

    public SessionService Session { get; }
    public string Title { get; }

    public bool IsManager => Session.IsManager;
    public bool IsDispecer => Session.IsDispecer;
    public bool IsSofer => Session.IsSofer;
    public bool IsManagerOrDispecer => Session.IsManagerOrDispecer;

    public string StatusMessage
    {
        get => _statusMessage;
        protected set => SetProperty(ref _statusMessage, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        protected set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        protected set => SetProperty(ref _isBusy, value);
    }

    public AsyncRelayCommand RefreshCommand { get; }

    public abstract Task LoadAsync();

    public async Task LoadSafeAsync()
    {
        ClearMessages();
        IsBusy = true;
        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected void ClearMessages()
    {
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;
    }

    protected void HandleException(Exception ex)
    {
        var inner = ex.InnerException?.Message ?? ex.Message;
        ErrorMessage = inner;
        StatusMessage = string.Empty;
    }
}
