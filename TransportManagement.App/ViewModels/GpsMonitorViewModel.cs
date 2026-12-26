using System.Collections.ObjectModel;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class GpsPinItem
{
    public int VehicleId { get; init; }
    public string PlateNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public decimal SpeedKmh { get; init; }
    public string LocationLabel { get; init; } = string.Empty;
    public DateTime RecordedAt { get; init; }
    public double MapX { get; init; }
    public double MapY { get; init; }
    public string BadgeColor => SpeedKmh > 5 ? "#16A34A" : (Status == "InService" ? "#DC2626" : "#2563EB");
}

public sealed class GpsMonitorViewModel : BaseModuleViewModel
{
    private readonly DispatcherTimer _liveTimer;
    private readonly Random _rng = new();
    private bool _isLiveSimulationRunning;
    private Vehicle? _selectedVehicle;
    private decimal _newLat = 45.6500m;
    private decimal _newLon = 25.6000m;
    private decimal _newSpeed = 75m;
    private string _newLocation = "DN1 Brasov - Centura";

    public GpsMonitorViewModel(SessionService session) : base(session, "Monitorizare GPS in Timp Real")
    {
        _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _liveTimer.Tick += async (_, _) => await SimulateTickAsync();

        ToggleLiveCommand = new RelayCommand(ToggleLive);
        RecordPingCommand = new AsyncRelayCommand(RecordManualPingAsync, () => SelectedVehicle is not null, HandleException);
    }

    public ObservableCollection<GpsPinItem> LatestPositions { get; } = new();
    public ObservableCollection<GpsTelemetry> TelemetryHistory { get; } = new();
    public ObservableCollection<Vehicle> Vehicles { get; } = new();

    public bool IsLiveSimulationRunning
    {
        get => _isLiveSimulationRunning;
        private set
        {
            if (SetProperty(ref _isLiveSimulationRunning, value))
                OnPropertyChanged(nameof(LiveButtonText));
        }
    }

    public string LiveButtonText => IsLiveSimulationRunning ? "Opreste Simulare Live GPS" : "Porneste Simulare Live GPS";

    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }
    public decimal NewLat { get => _newLat; set => SetProperty(ref _newLat, value); }
    public decimal NewLon { get => _newLon; set => SetProperty(ref _newLon, value); }
    public decimal NewSpeed { get => _newSpeed; set => SetProperty(ref _newSpeed, value); }
    public string NewLocation { get => _newLocation; set => SetProperty(ref _newLocation, value); }

    public RelayCommand ToggleLiveCommand { get; }
    public AsyncRelayCommand RecordPingCommand { get; }

    public void StopSimulation()
    {
        _liveTimer.Stop();
        IsLiveSimulationRunning = false;
    }

    private void ToggleLive()
    {
        if (IsLiveSimulationRunning)
        {
            StopSimulation();
            StatusMessage = "Simularea GPS in timp real a fost oprita.";
        }
        else
        {
            _liveTimer.Start();
            IsLiveSimulationRunning = true;
            StatusMessage = "Simulare GPS activa (actualizare la 3 secunde in baza de date).";
        }
    }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<Vehicle> vQuery = db.Vehicles.AsNoTracking();

        if (IsSofer)
        {
            var myVehicleIds = await db.TransportOrders
                .Where(o => o.AssignedDriverId == Session.UserId && o.AssignedVehicleId != null)
                .Select(o => o.AssignedVehicleId!.Value)
                .Distinct()
                .ToListAsync();
            vQuery = vQuery.Where(v => myVehicleIds.Contains(v.VehicleId));
        }

        var vehicles = await vQuery.OrderBy(v => v.PlateNumber).ToListAsync();
        Vehicles.Clear();
        foreach (var v in vehicles) Vehicles.Add(v);
        SelectedVehicle ??= Vehicles.FirstOrDefault();

        var vehicleIds = vehicles.Select(v => v.VehicleId).ToList();
        var history = await db.GpsTelemetry
            .Include(g => g.Vehicle)
            .Where(g => vehicleIds.Contains(g.VehicleId))
            .OrderByDescending(g => g.RecordedAt)
            .Take(40)
            .AsNoTracking()
            .ToListAsync();

        TelemetryHistory.Clear();
        foreach (var h in history) TelemetryHistory.Add(h);

        LatestPositions.Clear();
        foreach (var v in vehicles)
        {
            var last = history.FirstOrDefault(h => h.VehicleId == v.VehicleId);
            if (last is null) continue;
            var (x, y) = ProjectRomania(last.Latitude, last.Longitude);
            LatestPositions.Add(new GpsPinItem
            {
                VehicleId = v.VehicleId,
                PlateNumber = v.PlateNumber,
                Status = v.Status,
                Latitude = last.Latitude,
                Longitude = last.Longitude,
                SpeedKmh = last.SpeedKmh,
                LocationLabel = last.LocationLabel,
                RecordedAt = last.RecordedAt,
                MapX = x,
                MapY = y
            });
        }
    }

    private async Task SimulateTickAsync()
    {
        try
        {
            await using var db = DbContextFactory.Create();
            var activeVehicles = await db.Vehicles.Where(v => v.Status == "InCursa").ToListAsync();
            foreach (var v in activeVehicles)
            {
                var last = await db.GpsTelemetry
                    .Where(g => g.VehicleId == v.VehicleId)
                    .OrderByDescending(g => g.RecordedAt)
                    .FirstOrDefaultAsync();

                var baseLat = last?.Latitude ?? 45.75m;
                var baseLon = last?.Longitude ?? 24.15m;
                var nextLat = Math.Clamp(baseLat + (decimal)((_rng.NextDouble() - 0.45) * 0.06), 44.0m, 47.8m);
                var nextLon = Math.Clamp(baseLon + (decimal)((_rng.NextDouble() - 0.45) * 0.08), 21.0m, 28.5m);
                var speed = Math.Round((decimal)(68 + _rng.NextDouble() * 24), 1);

                db.GpsTelemetry.Add(new GpsTelemetry
                {
                    VehicleId = v.VehicleId,
                    Latitude = Math.Round(nextLat, 6),
                    Longitude = Math.Round(nextLon, 6),
                    SpeedKmh = speed,
                    HeadingDeg = _rng.Next(0, 360),
                    LocationLabel = $"In tranzit GPS ({nextLat:F2}N, {nextLon:F2}E)",
                    RecordedAt = DateTime.Now
                });
            }

            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StopSimulation();
            HandleException(ex);
        }
    }

    private async Task RecordManualPingAsync()
    {
        if (SelectedVehicle is null) return;
        ClearMessages();

        if (NewLat < -90m || NewLat > 90m || NewLon < -180m || NewLon > 180m || NewSpeed < 0m)
        {
            ErrorMessage = "Coordonate GPS sau viteza invalide (Lat: -90..90, Lon: -180..180, Viteza >= 0).";
            return;
        }

        await using var db = DbContextFactory.Create();
        db.GpsTelemetry.Add(new GpsTelemetry
        {
            VehicleId = SelectedVehicle.VehicleId,
            Latitude = NewLat,
            Longitude = NewLon,
            SpeedKmh = NewSpeed,
            HeadingDeg = 90,
            LocationLabel = string.IsNullOrWhiteSpace(NewLocation) ? "Pozitie raportata manual" : NewLocation.Trim(),
            RecordedAt = DateTime.Now
        });
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Pozitie GPS inregistrata pentru {SelectedVehicle.PlateNumber}.";
    }

    private static (double X, double Y) ProjectRomania(decimal lat, decimal lon)
    {
        // Romania bounding box: Lat 43.6..48.3, Lon 20.2..29.7 -> Canvas 620x310
        double normX = ((double)lon - 20.2) / (29.7 - 20.2);
        double normY = 1.0 - (((double)lat - 43.6) / (48.3 - 43.6));
        double x = Math.Clamp(normX * 560 + 20, 20, 580);
        double y = Math.Clamp(normY * 260 + 18, 18, 275);
        return (x, y);
    }
}
