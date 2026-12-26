using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class FuelReportsViewModel : BaseModuleViewModel
{
    private Vehicle? _selectedVehicle;
    private TransportOrder? _selectedOrder;
    private decimal _liters = 120;
    private decimal _pricePerLiter = 7.45m;
    private decimal _odometerKm = 185000;
    private decimal _distanceSinceLastKm = 380;
    private string _stationName = "OMV Autostrada A1";

    public FuelReportsViewModel(SessionService session) : base(session, "Rapoarte Consum Combustibil")
    {
        AddFuelLogCommand = new AsyncRelayCommand(AddFuelLogAsync, () => SelectedVehicle is not null, HandleException);
        ExportCsvCommand = new RelayCommand(ExportCsv, () => IsManagerOrDispecer && ReportRows.Count > 0);
    }

    public ObservableCollection<FuelConsumptionReportRow> ReportRows { get; } = new();
    public ObservableCollection<FuelLog> FuelLogs { get; } = new();
    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public ObservableCollection<TransportOrder> Orders { get; } = new();

    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }
    public TransportOrder? SelectedOrder { get => _selectedOrder; set => SetProperty(ref _selectedOrder, value); }
    public decimal Liters { get => _liters; set => SetProperty(ref _liters, value); }
    public decimal PricePerLiter { get => _pricePerLiter; set => SetProperty(ref _pricePerLiter, value); }
    public decimal OdometerKm { get => _odometerKm; set => SetProperty(ref _odometerKm, value); }
    public decimal DistanceSinceLastKm { get => _distanceSinceLastKm; set => SetProperty(ref _distanceSinceLastKm, value); }
    public string StationName { get => _stationName; set => SetProperty(ref _stationName, value); }

    public AsyncRelayCommand AddFuelLogCommand { get; }
    public RelayCommand ExportCsvCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();

        var report = await db.FuelConsumptionReport.AsNoTracking().OrderByDescending(r => r.AvgConsumptionPer100Km).ToListAsync();
        ReportRows.Clear();
        foreach (var r in report) ReportRows.Add(r);

        var logsQuery = db.FuelLogs
            .Include(f => f.Vehicle)
            .Include(f => f.Driver)
            .Include(f => f.Order)
            .AsNoTracking();

        if (IsSofer)
            logsQuery = logsQuery.Where(f => f.DriverId == Session.UserId);

        var logs = await logsQuery.OrderByDescending(f => f.RefuelDate).ToListAsync();
        FuelLogs.Clear();
        foreach (var l in logs) FuelLogs.Add(l);

        var vehicles = await db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();
        Vehicles.Clear();
        foreach (var v in vehicles) Vehicles.Add(v);
        SelectedVehicle ??= Vehicles.FirstOrDefault();

        var ordersQuery = db.TransportOrders.AsNoTracking();
        if (IsSofer) ordersQuery = ordersQuery.Where(o => o.AssignedDriverId == Session.UserId);
        var orders = await ordersQuery.OrderByDescending(o => o.OrderId).ToListAsync();
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
    }

    private async Task AddFuelLogAsync()
    {
        ClearMessages();
        if (SelectedVehicle is null || Liters <= 0 || PricePerLiter <= 0 || DistanceSinceLastKm <= 0)
        {
            ErrorMessage = "Completati valori pozitive pentru litri, pret/litru si distanta parcursa.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var log = new FuelLog
        {
            VehicleId = SelectedVehicle.VehicleId,
            DriverId = Session.UserId,
            OrderId = SelectedOrder?.OrderId,
            RefuelDate = DateTime.Now,
            Liters = Liters,
            PricePerLiter = PricePerLiter,
            OdometerKm = OdometerKm,
            DistanceSinceLastKm = DistanceSinceLastKm,
            StationName = string.IsNullOrWhiteSpace(StationName) ? "Statie carburant" : StationName.Trim()
        };

        db.FuelLogs.Add(log);

        var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.VehicleId == SelectedVehicle.VehicleId);
        if (vehicle is not null && OdometerKm > vehicle.CurrentOdometerKm)
            vehicle.CurrentOdometerKm = OdometerKm;

        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = "Alimentarea a fost inregistrata si raportul de consum a fost recalculat.";
    }

    public static string SanitizeCsvCell(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && (text[0] == '=' || text[0] == '+' || text[0] == '-' || text[0] == '@' || text[0] == '\t' || text[0] == '\r'))
            text = "'" + text;

        if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            text = "\"" + text.Replace("\"", "\"\"") + "\"";

        return text;
    }

    private void ExportCsv()
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"Raport_Combustibil_{DateTime.Now:yyyyMMdd}.csv",
            Filter = "CSV files (*.csv)|*.csv"
        };
        if (dialog.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("NrInmatriculare,Vehicul,Combustibil,NrAlimentari,TotalLitri,TotalKm,CostTotalRON,ConsumMediu_L_100km");
        foreach (var r in ReportRows)
        {
            sb.AppendLine(string.Join(",",
                SanitizeCsvCell(r.PlateNumber),
                SanitizeCsvCell(r.VehicleName),
                SanitizeCsvCell(r.FuelType),
                r.RefuelCount,
                r.TotalLiters,
                r.TotalDistanceKm,
                r.TotalCostRon,
                r.AvgConsumptionPer100Km));
        }
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        StatusMessage = $"Raport exportat in {dialog.FileName}";
    }
}
