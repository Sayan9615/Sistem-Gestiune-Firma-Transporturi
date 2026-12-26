using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private string _username = "manager";
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;
    private bool _isBusy;

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
        LoginCommand = new AsyncRelayCommand(ExecuteLoginAsync, () => !IsBusy, ex => ErrorMessage = ex.Message);
        FillDemoCommand = new RelayCommand(FillDemoCredentials);
    }

    public event Action<User>? LoginSucceeded;

    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public AsyncRelayCommand LoginCommand { get; }
    public RelayCommand FillDemoCommand { get; }

    private void FillDemoCredentials(object? param)
    {
        ErrorMessage = string.Empty;
        switch (param?.ToString())
        {
            case "Manager":
                Username = "manager";
                Password = "manager123";
                break;
            case "Dispecer":
                Username = "dispecer";
                Password = "dispecer123";
                break;
            case "Sofer":
                Username = "sofer1";
                Password = "sofer123";
                break;
        }
    }

    private async Task ExecuteLoginAsync()
    {
        ErrorMessage = string.Empty;
        IsBusy = true;
        try
        {
            var result = await _authService.LoginAsync(Username, Password);
            if (!result.Success || result.User is null)
            {
                ErrorMessage = result.Message;
                return;
            }

            LoginSucceeded?.Invoke(result.User);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
