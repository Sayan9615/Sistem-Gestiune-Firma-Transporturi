using System.Windows;
using TransportManagement.App.Services;
using TransportManagement.App.ViewModels;

namespace TransportManagement.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public event Action? LogoutRequested;

    public MainWindow(SessionService session)
    {
        InitializeComponent();
        _viewModel = new MainViewModel(session);
        DataContext = _viewModel;
        Closed += (_, _) => _viewModel.Cleanup();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Cleanup();
        LogoutRequested?.Invoke();
    }
}
