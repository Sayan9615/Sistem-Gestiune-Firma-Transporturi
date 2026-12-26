using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class RoutesViewModel : BaseModuleViewModel
{
    private RoutePlan? _selectedRoute;
    private TransportOrder? _selectedOrder;
    private string _routeName = string.Empty;
    private string _startCity = string.Empty;
    private string _endCity = string.Empty;
    private string _waypoints = string.Empty;
    private decimal _estimatedDistanceKm = 350;
    private decimal _estimatedDurationHours = 5.5m;

    public RoutesViewModel(SessionService session) : base(session, "Planificare Rute")
    {
        AddRouteCommand = new AsyncRelayCommand(AddRouteAsync, () => IsManagerOrDispecer, HandleException);
        SetStatusCommand = new AsyncRelayCommand(SetRouteStatusAsync, _ => SelectedRoute is not null, HandleException);
    }

    public ObservableCollection<RoutePlan> Routes { get; } = new();
    public ObservableCollection<TransportOrder> AvailableOrders { get; } = new();

    public RoutePlan? SelectedRoute
    {
        get => _selectedRoute;
        set => SetProperty(ref _selectedRoute, value);
    }

    public TransportOrder? SelectedOrder
    {
        get => _selectedOrder;
        set => SetProperty(ref _selectedOrder, value);
    }

    public string RouteName { get => _routeName; set => SetProperty(ref _routeName, value); }
    public string StartCity { get => _startCity; set => SetProperty(ref _startCity, value); }
    public string EndCity { get => _endCity; set => SetProperty(ref _endCity, value); }
    public string Waypoints { get => _waypoints; set => SetProperty(ref _waypoints, value); }
    public decimal EstimatedDistanceKm { get => _estimatedDistanceKm; set => SetProperty(ref _estimatedDistanceKm, value); }
    public decimal EstimatedDurationHours { get => _estimatedDurationHours; set => SetProperty(ref _estimatedDurationHours, value); }

    public AsyncRelayCommand AddRouteCommand { get; }
    public AsyncRelayCommand SetStatusCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        var query = db.Routes
            .Include(r => r.Order).ThenInclude(o => o.Client)
            .Include(r => r.Order).ThenInclude(o => o.AssignedDriver)
            .AsNoTracking();

        if (IsSofer)
            query = query.Where(r => r.Order.AssignedDriverId == Session.UserId);

        var items = await query.OrderByDescending(r => r.RouteId).ToListAsync();
        Routes.Clear();
        foreach (var item in items) Routes.Add(item);

        if (IsManagerOrDispecer)
        {
            var orders = await db.TransportOrders
                .Include(o => o.Client)
                .Where(o => o.Status != "Anulata" && o.Status != "Facturata")
                .OrderByDescending(o => o.OrderId)
                .AsNoTracking()
                .ToListAsync();
            AvailableOrders.Clear();
            foreach (var o in orders) AvailableOrders.Add(o);
            SelectedOrder ??= AvailableOrders.FirstOrDefault();
        }
    }

    private async Task AddRouteAsync()
    {
        ClearMessages();
        if (SelectedOrder is null || string.IsNullOrWhiteSpace(RouteName) || string.IsNullOrWhiteSpace(StartCity) || string.IsNullOrWhiteSpace(EndCity))
        {
            ErrorMessage = "Selectati comanda si completati denumirea rutei, orasul de plecare si destinatia.";
            return;
        }

        if (EstimatedDistanceKm <= 0 || EstimatedDurationHours <= 0)
        {
            ErrorMessage = "Distanta si durata estimata trebuie sa fie pozitive.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var route = new RoutePlan
        {
            OrderId = SelectedOrder.OrderId,
            RouteName = RouteName.Trim(),
            StartCity = StartCity.Trim(),
            EndCity = EndCity.Trim(),
            Waypoints = string.IsNullOrWhiteSpace(Waypoints) ? null : Waypoints.Trim(),
            EstimatedDistanceKm = EstimatedDistanceKm,
            EstimatedDurationHours = EstimatedDurationHours,
            PlannedDeparture = DateTime.Now.AddHours(1),
            PlannedArrival = DateTime.Now.AddHours((double)EstimatedDurationHours + 1),
            RouteStatus = "Planificata"
        };

        db.Routes.Add(route);
        await db.SaveChangesAsync();

        RouteName = StartCity = EndCity = Waypoints = string.Empty;
        await LoadAsync();
        StatusMessage = "Ruta a fost planificata si salvata in baza de date.";
    }

    private async Task SetRouteStatusAsync(object? statusParam)
    {
        if (SelectedRoute is null || statusParam is not string newStatus) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Routes.FirstOrDefaultAsync(r => r.RouteId == SelectedRoute.RouteId);
        if (entity is null) return;

        entity.RouteStatus = newStatus;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Statusul rutei a fost actualizat la '{newStatus}'.";
    }
}
