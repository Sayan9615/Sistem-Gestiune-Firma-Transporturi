using System.Windows;
using System.Windows.Controls;
using TransportManagement.App.Models;
using TransportManagement.App.Services;
using TransportManagement.App.ViewModels;

namespace TransportManagement.App.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    public User? AuthenticatedUser { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        _viewModel = new LoginViewModel(new AuthService());
        _viewModel.LoginSucceeded += OnLoginSucceeded;
        DataContext = _viewModel;
    }

    private void OnLoginSucceeded(User user)
    {
        AuthenticatedUser = user;
        DialogResult = true;
        Close();
    }

    private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox pb)
            _viewModel.Password = pb.Password;
    }

    private void QuickDemo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string role)
        {
            _viewModel.FillDemoCommand.Execute(role);
            PwdBox.Password = _viewModel.Password;
        }
    }
}
