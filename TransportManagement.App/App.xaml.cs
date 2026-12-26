using System.Windows;
using TransportManagement.App.Services;
using TransportManagement.App.Views;

namespace TransportManagement.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShowLoginAndMainLoop();
    }

    private void ShowLoginAndMainLoop()
    {
        var session = new SessionService();
        var login = new LoginWindow();
        if (login.ShowDialog() != true || login.AuthenticatedUser is null)
        {
            Shutdown();
            return;
        }

        session.SetUser(login.AuthenticatedUser);
        var main = new MainWindow(session);
        MainWindow = main;
        main.LogoutRequested += () =>
        {
            main.Close();
            ShowLoginAndMainLoop();
        };
        main.Closed += (_, _) =>
        {
            if (Windows.Count == 0)
                Shutdown();
        };
        main.Show();
    }
}
