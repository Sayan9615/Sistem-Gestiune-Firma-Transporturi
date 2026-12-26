using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class FleetViewModel : BaseModuleViewModel
{
    private Vehicle? _selectedVehicle;
    private string _plateNumber = string.Empty;
    private string _brand = string.Empty;
    private string _model = string.Empty;
    private int _manufactureYear = 2023;
    private decimal _capacityKg = 20000;
    private string _fuelType = "Motorina";
    private decimal _odometerKm = 50000;
    private DateTime _itpExpiry = DateTime.Today.AddMonths(10);
    private DateTime _rcaExpiry = DateTime.Today.AddMonths(8);
    private DateTime _rovinietaExpiry = DateTime.Today.AddMonths(6);
    private string _statusFilter = "Toate";

    public FleetViewModel(SessionService session) : base(session, "Gestionarea Flotei")
    {
        AddVehicleCommand = new AsyncRelayCommand(AddVehicleAsync, () => IsManager, HandleException);
        ChangeStatusCommand = new AsyncRelayCommand(ChangeVehicleStatusAsync, _ => IsManagerOrDispecer && SelectedVehicle is not null, HandleException);
    }

    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public string[] FuelTypes { get; } = ["Motorina", "Benzina", "GPL", "Electric", "Hibrid"];
    public string[] StatusFilters { get; } = ["Toate", "Disponibil", "InCursa", "InService", "Inactiv"];

    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }
    public string PlateNumber { get => _plateNumber; set => SetProperty(ref _plateNumber, value); }
    public string Brand { get => _brand; set => SetProperty(ref _brand, value); }
    public string Model { get => _model; set => SetProperty(ref _model, value); }
    public int ManufactureYear { get => _manufactureYear; set => SetProperty(ref _manufactureYear, value); }
    public decimal CapacityKg { get => _capacityKg; set => SetProperty(ref _capacityKg, value); }
    public string FuelType { get => _fuelType; set => SetProperty(ref _fuelType, value); }
    public decimal OdometerKm { get => _odometerKm; set => SetProperty(ref _odometerKm, value); }
    public DateTime ItpExpiry { get => _itpExpiry; set => SetProperty(ref _itpExpiry, value); }
    public DateTime RcaExpiry { get => _rcaExpiry; set => SetProperty(ref _rcaExpiry, value); }
    public DateTime RovinietaExpiry { get => _rovinietaExpiry; set => SetProperty(ref _rovinietaExpiry, value); }

    public string StatusFilter
    {
        get => _statusFilter;
        set
        {
            if (SetProperty(ref _statusFilter, value))
                _ = LoadSafeAsync();
        }
    }

    public AsyncRelayCommand AddVehicleCommand { get; }
    public AsyncRelayCommand ChangeStatusCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();
        IQueryable<Vehicle> query = db.Vehicles.AsNoTracking();

        if (IsSofer)
        {
            var myVehicleIds = await db.TransportOrders
                .Where(o => o.AssignedDriverId == Session.UserId && o.AssignedVehicleId != null)
                .Select(o => o.AssignedVehicleId!.Value)
                .Distinct()
                .ToListAsync();
            query = query.Where(v => myVehicleIds.Contains(v.VehicleId));
        }
        else if (StatusFilter != "Toate")
        {
            query = query.Where(v => v.Status == StatusFilter);
        }

        var list = await query.OrderBy(v => v.PlateNumber).ToListAsync();
        Vehicles.Clear();
        foreach (var v in list) Vehicles.Add(v);
    }

    private async Task AddVehicleAsync()
    {
        ClearMessages();
        if (!IsManager)
        {
            ErrorMessage = "Acces interzis: doar Managerul poate adauga vehicule in flota.";
            return;
        }

        if (string.IsNullOrWhiteSpace(PlateNumber) || string.IsNullOrWhiteSpace(Brand) || string.IsNullOrWhiteSpace(Model))
        {
            ErrorMessage = "Completati numarul de inmatriculare, marca si modelul.";
            return;
        }

        if (ManufactureYear < 1995 || ManufactureYear > 2035 || CapacityKg <= 0 || OdometerKm < 0)
        {
            ErrorMessage = "Verificati anul fabricatiei (1995-2035), capacitatea (> 0) si kilometrajul (>= 0).";
            return;
        }

        var normalizedPlate = PlateNumber.Trim().ToUpperInvariant();
        await using var db = DbContextFactory.Create();
        if (await db.Vehicles.AnyAsync(v => v.PlateNumber == normalizedPlate))
        {
            ErrorMessage = $"Vehiculul cu numarul '{normalizedPlate}' exista deja in flota.";
            return;
        }

        var vehicle = new Vehicle
        {
            PlateNumber = normalizedPlate,
            Brand = Brand.Trim(),
            Model = Model.Trim(),
            ManufactureYear = ManufactureYear,
            CapacityKg = CapacityKg,
            FuelType = FuelType,
            Status = "Disponibil",
            CurrentOdometerKm = OdometerKm,
            ItpExpiry = ItpExpiry,
            RcaExpiry = RcaExpiry,
            CascoExpiry = RcaExpiry,
            RovinietaExpiry = RovinietaExpiry
        };

        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        PlateNumber = Brand = Model = string.Empty;
        await LoadAsync();
        StatusMessage = $"Vehiculul {vehicle.PlateNumber} a fost adaugat in flota.";
    }

    private async Task ChangeVehicleStatusAsync(object? param)
    {
        if (SelectedVehicle is null || param is not string newStatus) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        var entity = await db.Vehicles.FirstOrDefaultAsync(v => v.VehicleId == SelectedVehicle.VehicleId);
        if (entity is null) return;

        entity.Status = newStatus;
        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Statusul vehiculului {entity.PlateNumber} a fost schimbat in '{newStatus}'.";
    }
}
