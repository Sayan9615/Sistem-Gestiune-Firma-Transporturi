using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class MaintenanceViewModel : BaseModuleViewModel
{
    private MaintenanceRecord? _selectedRecord;
    private Vehicle? _selectedVehicle;
    private string _maintenanceType = "DefectiuneTraseu";
    private string _urgency = "Medie";
    private string _description = string.Empty;
    private DateTime _scheduledDate = DateTime.Today;
    private decimal _costRon = 500;

    public MaintenanceViewModel(SessionService session) : base(session, "Mentenanta, Revizii si Defectiuni")
    {
        AddRecordCommand = new AsyncRelayCommand(AddRecordAsync, () => SelectedVehicle is not null, HandleException);
        UpdateStatusCommand = new AsyncRelayCommand(UpdateStatusAsync, _ => SelectedRecord is not null && IsManagerOrDispecer, HandleException);
    }

    public ObservableCollection<MaintenanceRecord> Records { get; } = new();
    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public string[] MaintenanceTypes { get; } = ["DefectiuneTraseu", "Revizie", "Reparatie", "ITP"];
    public string[] UrgencyLevels { get; } = ["Scazuta", "Medie", "Critica"];

    public MaintenanceRecord? SelectedRecord { get => _selectedRecord; set => SetProperty(ref _selectedRecord, value); }
    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }
    public string MaintenanceType { get => _maintenanceType; set => SetProperty(ref _maintenanceType, value); }
    public string Urgency { get => _urgency; set => SetProperty(ref _urgency, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public DateTime ScheduledDate { get => _scheduledDate; set => SetProperty(ref _scheduledDate, value); }
    public decimal CostRon { get => _costRon; set => SetProperty(ref _costRon, value); }

    public AsyncRelayCommand AddRecordCommand { get; }
    public AsyncRelayCommand UpdateStatusCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        var records = await db.MaintenanceRecords
            .Include(m => m.Vehicle)
            .Include(m => m.ReportedByUser)
            .Include(m => m.ApprovedByUser)
            .AsNoTracking()
            .OrderByDescending(m => m.MaintenanceId)
            .ToListAsync();

        Records.Clear();
        foreach (var r in records) Records.Add(r);

        var vehicles = await db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();
        Vehicles.Clear();
        foreach (var v in vehicles) Vehicles.Add(v);
        SelectedVehicle ??= Vehicles.FirstOrDefault();
    }

    private async Task AddRecordAsync()
    {
        ClearMessages();
        if (SelectedVehicle is null || string.IsNullOrWhiteSpace(Description))
        {
            ErrorMessage = "Selectati vehiculul si descrieti problema sau revizia.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var record = new MaintenanceRecord
        {
            VehicleId = SelectedVehicle.VehicleId,
            ReportedByUserId = Session.UserId,
            MaintenanceType = MaintenanceType,
            Urgency = Urgency,
            Description = Description.Trim(),
            ScheduledDate = ScheduledDate,
            CostRon = IsSofer ? 0 : CostRon,
            Status = "Raportata"
        };

        db.MaintenanceRecords.Add(record);
        await db.SaveChangesAsync();

        Description = string.Empty;
        await LoadAsync();
        StatusMessage = "Inregistrarea de mentenanta a fost salvata.";
    }

    private async Task UpdateStatusAsync(object? param)
    {
        if (SelectedRecord is null || param is not string newStatus) return;
        ClearMessages();

        if ((newStatus == "Aprobata" || newStatus == "Respinsa") && !IsManager)
        {
            ErrorMessage = "Doar Managerul poate aproba sau respinge costurile de mentenanta.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var entity = await db.MaintenanceRecords.FirstOrDefaultAsync(m => m.MaintenanceId == SelectedRecord.MaintenanceId);
        if (entity is null) return;

        entity.Status = newStatus;
        if (newStatus == "Aprobata") entity.ApprovedByUserId = Session.UserId;
        if (newStatus == "Finalizata") entity.CompletedDate = DateTime.Today;

        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Status actualizat la '{newStatus}' (trigger-ul SQL sincronizeaza automat statusul vehiculului).";
    }
}
