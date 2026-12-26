using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class DashboardKpiViewModel : BaseModuleViewModel
{
    private int _activeOrdersCount;
    private int _availableVehiclesCount;
    private int _openIncidentsCount;
    private int _unreadNotificationsCount;
    private decimal _totalNetProfitRon;
    private decimal _myScorePercent;

    public DashboardKpiViewModel(SessionService session) : base(session, "Dashboard KPI si Performanta") { }

    public ObservableCollection<DriverPerformanceKpiRow> DriverKpis { get; } = new();
    public ObservableCollection<OrderProfitabilityRow> OrderProfitability { get; } = new();

    public int ActiveOrdersCount { get => _activeOrdersCount; private set => SetProperty(ref _activeOrdersCount, value); }
    public int AvailableVehiclesCount { get => _availableVehiclesCount; private set => SetProperty(ref _availableVehiclesCount, value); }
    public int OpenIncidentsCount { get => _openIncidentsCount; private set => SetProperty(ref _openIncidentsCount, value); }
    public int UnreadNotificationsCount { get => _unreadNotificationsCount; private set => SetProperty(ref _unreadNotificationsCount, value); }
    public decimal TotalNetProfitRon { get => _totalNetProfitRon; private set => SetProperty(ref _totalNetProfitRon, value); }
    public decimal MyScorePercent { get => _myScorePercent; private set => SetProperty(ref _myScorePercent, value); }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();

        ActiveOrdersCount = await db.TransportOrders.CountAsync(o =>
            (o.Status == "Noua" || o.Status == "Alocata" || o.Status == "Incarcata" || o.Status == "InTranzit")
            && (!IsSofer || o.AssignedDriverId == Session.UserId));

        AvailableVehiclesCount = await db.Vehicles.CountAsync(v => v.Status == "Disponibil");

        OpenIncidentsCount = await db.Incidents.CountAsync(i =>
            i.Status != "Rezolvat" && (!IsSofer || i.DriverId == Session.UserId));

        UnreadNotificationsCount = await db.Notifications.CountAsync(n =>
            !n.IsRead && (n.RecipientUserId == Session.UserId || (n.RecipientUserId == null && n.RecipientRoleId == null)));

        IQueryable<DriverPerformanceKpiRow> kpiQuery = db.DriverPerformanceKpis.AsNoTracking();
        if (IsSofer)
            kpiQuery = kpiQuery.Where(k => k.DriverId == Session.UserId);

        var kpis = await kpiQuery.OrderByDescending(k => k.CompletedOrders).ToListAsync();
        DriverKpis.Clear();
        foreach (var k in kpis) DriverKpis.Add(k);

        MyScorePercent = IsSofer && kpis.Count > 0 ? kpis[0].PerformanceScore : 0;

        OrderProfitability.Clear();
        if (IsManager)
        {
            var profits = await db.OrderProfitability.AsNoTracking().OrderByDescending(p => p.OrderId).ToListAsync();
            foreach (var p in profits) OrderProfitability.Add(p);
            TotalNetProfitRon = profits.Sum(p => p.NetProfitRon);
        }
    }
}
