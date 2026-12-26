using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class IncidentsViewModel : BaseModuleViewModel
{
    private Incident? _selectedIncident;
    private Vehicle? _selectedVehicle;
    private string _incidentType = "Blocaj";
    private string _location = string.Empty;
    private string _description = string.Empty;
    private decimal _costRon;

    public IncidentsViewModel(SessionService session) : base(session, "Incidente, Accidente si Amenzi")
    {
        AddIncidentCommand = new AsyncRelayCommand(AddIncidentAsync, () => SelectedVehicle is not null, HandleException);
        UpdateStatusCommand = new AsyncRelayCommand(UpdateStatusAsync, _ => SelectedIncident is not null && IsManagerOrDispecer, HandleException);
        UpdateClaimCommand = new AsyncRelayCommand(UpdateClaimAsync, _ => SelectedIncident is not null && IsManager, HandleException);
    }

    public ObservableCollection<Incident> Incidents { get; } = new();
    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public string[] IncidentTypes { get; } = ["Blocaj", "Pana", "Amenda", "Accident"];

    public Incident? SelectedIncident { get => _selectedIncident; set => SetProperty(ref _selectedIncident, value); }
    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }
    public string IncidentType { get => _incidentType; set => SetProperty(ref _incidentType, value); }
    public string Location { get => _location; set => SetProperty(ref _location, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public decimal CostRon { get => _costRon; set => SetProperty(ref _costRon, value); }

    public AsyncRelayCommand AddIncidentCommand { get; }
    public AsyncRelayCommand UpdateStatusCommand { get; }
    public AsyncRelayCommand UpdateClaimCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<Incident> query = db.Incidents
            .Include(i => i.Vehicle)
            .Include(i => i.Driver)
            .Include(i => i.HandledByUser)
            .AsNoTracking();

        if (IsSofer)
            query = query.Where(i => i.DriverId == Session.UserId);

        var items = await query.OrderByDescending(i => i.IncidentDate).ToListAsync();
        Incidents.Clear();
        foreach (var i in items) Incidents.Add(i);

        var vehicles = await db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();
        Vehicles.Clear();
        foreach (var v in vehicles) Vehicles.Add(v);
        SelectedVehicle ??= Vehicles.FirstOrDefault();
    }

    private async Task AddIncidentAsync()
    {
        ClearMessages();
        if (SelectedVehicle is null || string.IsNullOrWhiteSpace(Location) || string.IsNullOrWhiteSpace(Description))
        {
            ErrorMessage = "Selectati vehiculul si completati locatia si descrierea incidentului.";
            return;
        }

        await using var db = DbContextFactory.Create();
        db.Incidents.Add(new Incident
        {
            VehicleId = SelectedVehicle.VehicleId,
            DriverId = Session.UserId,
            IncidentType = IncidentType,
            IncidentDate = DateTime.Now,
            Location = Location.Trim(),
            Description = Description.Trim(),
            FineOrDamageCostRon = Math.Max(0, CostRon),
            InsuranceClaimStatus = IncidentType == "Accident" ? "Deschis" : "FaraDosar",
            Status = "Nou"
        });
        await db.SaveChangesAsync();

        Location = Description = string.Empty;
        CostRon = 0;
        await LoadAsync();
        StatusMessage = "Incidentul a fost inregistrat si trimis spre dispecerat.";
    }

    private async Task UpdateStatusAsync(object? param)
    {
        if (SelectedIncident is null || param is not string newStatus) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == SelectedIncident.IncidentId);
        if (entity is null) return;

        entity.Status = newStatus;
        entity.HandledByUserId = Session.UserId;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Statusul incidentului a fost actualizat la '{newStatus}'.";
    }

    private async Task UpdateClaimAsync(object? param)
    {
        if (SelectedIncident is null || param is not string claimStatus) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Incidents.FirstOrDefaultAsync(i => i.IncidentId == SelectedIncident.IncidentId);
        if (entity is null) return;

        entity.InsuranceClaimStatus = claimStatus;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Dosarul de dauna/asigurare a fost actualizat la '{claimStatus}'.";
    }
}
