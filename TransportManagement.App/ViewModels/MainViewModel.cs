using System.Collections.ObjectModel;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class NavigationItem
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Category { get; init; }
    public required BaseModuleViewModel ViewModel { get; init; }
}

public sealed class MainViewModel : ObservableObject
{
    private NavigationItem? _selectedNavItem;
    private readonly GpsMonitorViewModel _gpsVm;

    public MainViewModel(SessionService session)
    {
        Session = session;
        _gpsVm = new GpsMonitorViewModel(session);

        // Construim meniul dinamic in functie de rol (RBAC)
        AddNav("dashboard", "Dashboard & KPI", "General", new DashboardKpiViewModel(session));
        AddNav("orders", session.IsSofer ? "Cursele Mele" : "Comenzi & Clienti", "Operatiuni", new OrdersClientsViewModel(session));
        AddNav("routes", "Planificare Rute", "Operatiuni", new RoutesViewModel(session));
        AddNav("fleet", session.IsSofer ? "Vehiculul Meu" : "Flota Vehicule", "Flota", new FleetViewModel(session));
        AddNav("gps", "Monitorizare GPS Live", "Flota", _gpsVm);
        AddNav("fuel", "Consum Combustibil", "Flota", new FuelReportsViewModel(session));
        AddNav("maintenance", "Mentenanta & Revizii", "Flota", new MaintenanceViewModel(session));
        AddNav("documents", "Documente (CMR / POD)", "Operatiuni", new DocumentsViewModel(session));
        AddNav("hours", "Timpi Conducere / Pontaj", "Soferi", new DriverHoursViewModel(session));
        AddNav("incidents", "Incidente & Amenzi", "Operatiuni", new IncidentsViewModel(session));
        AddNav("expenses", "Cheltuieli & Deconturi", "Financiar", new ExpensesViewModel(session));

        // Soferul NU are acces la Facturare & Incasari
        if (session.IsManagerOrDispecer)
            AddNav("invoices", "Facturare & Incasari", "Financiar", new InvoicesViewModel(session));

        AddNav("notifications", "Notificari & Mesagerie", "Comunicare", new NotificationsViewModel(session));
        AddNav("users", session.IsManager ? "Conturi & Audit (RBAC)" : "Profil & Cont", "Administrare", new UsersRbacViewModel(session));

        SelectedNavItem = NavigationItems.FirstOrDefault();
    }

    public SessionService Session { get; }
    public ObservableCollection<NavigationItem> NavigationItems { get; } = new();

    public string UserDisplay => $"{Session.FullName} ({Session.RoleName})";

    public NavigationItem? SelectedNavItem
    {
        get => _selectedNavItem;
        set
        {
            if (SetProperty(ref _selectedNavItem, value))
            {
                OnPropertyChanged(nameof(CurrentViewModel));
                if (value is not null)
                    _ = value.ViewModel.LoadSafeAsync();
            }
        }
    }

    public BaseModuleViewModel? CurrentViewModel => SelectedNavItem?.ViewModel;

    public void Cleanup() => _gpsVm.StopSimulation();

    private void AddNav(string key, string label, string category, BaseModuleViewModel vm)
    {
        NavigationItems.Add(new NavigationItem
        {
            Key = key,
            Label = label,
            Category = category,
            ViewModel = vm
        });
    }
}
