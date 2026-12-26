using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Infrastructure;
using TransportManagement.App.Models;
using TransportManagement.App.Services;

namespace TransportManagement.App.ViewModels;

public sealed class OrdersClientsViewModel : BaseModuleViewModel
{
    private TransportOrder? _selectedOrder;
    private Client? _selectedClient;
    private User? _selectedDriver;
    private Vehicle? _selectedVehicle;
    private string _originAddress = string.Empty;
    private string _destinationAddress = string.Empty;
    private string _cargoDescription = string.Empty;
    private decimal _weightKg = 10000;
    private decimal _agreedPriceRon = 4500;

    // New client fields
    private string _newCompanyName = string.Empty;
    private string _newCui = string.Empty;
    private string _newContactPerson = string.Empty;
    private string _newPhone = string.Empty;
    private string _newEmail = string.Empty;
    private string _newAddress = string.Empty;

    public OrdersClientsViewModel(SessionService session) : base(session, "Comenzi de Transport si Clienti")
    {
        AddClientCommand = new AsyncRelayCommand(AddClientAsync, () => IsManagerOrDispecer, HandleException);
        AddOrderCommand = new AsyncRelayCommand(AddOrderAsync, () => IsManagerOrDispecer, HandleException);
        AssignOrderCommand = new AsyncRelayCommand(AssignOrderViaSpAsync, () => IsManagerOrDispecer && SelectedOrder is not null && SelectedDriver is not null && SelectedVehicle is not null, HandleException);
        UpdateStatusCommand = new AsyncRelayCommand(UpdateOrderStatusAsync, _ => SelectedOrder is not null, HandleException);
    }

    public ObservableCollection<TransportOrder> Orders { get; } = new();
    public ObservableCollection<Client> Clients { get; } = new();
    public ObservableCollection<User> Drivers { get; } = new();
    public ObservableCollection<Vehicle> AvailableVehicles { get; } = new();

    public TransportOrder? SelectedOrder { get => _selectedOrder; set => SetProperty(ref _selectedOrder, value); }
    public Client? SelectedClient { get => _selectedClient; set => SetProperty(ref _selectedClient, value); }
    public User? SelectedDriver { get => _selectedDriver; set => SetProperty(ref _selectedDriver, value); }
    public Vehicle? SelectedVehicle { get => _selectedVehicle; set => SetProperty(ref _selectedVehicle, value); }

    public string OriginAddress { get => _originAddress; set => SetProperty(ref _originAddress, value); }
    public string DestinationAddress { get => _destinationAddress; set => SetProperty(ref _destinationAddress, value); }
    public string CargoDescription { get => _cargoDescription; set => SetProperty(ref _cargoDescription, value); }
    public decimal WeightKg { get => _weightKg; set => SetProperty(ref _weightKg, value); }
    public decimal AgreedPriceRon { get => _agreedPriceRon; set => SetProperty(ref _agreedPriceRon, value); }

    public string NewCompanyName { get => _newCompanyName; set => SetProperty(ref _newCompanyName, value); }
    public string NewCui { get => _newCui; set => SetProperty(ref _newCui, value); }
    public string NewContactPerson { get => _newContactPerson; set => SetProperty(ref _newContactPerson, value); }
    public string NewPhone { get => _newPhone; set => SetProperty(ref _newPhone, value); }
    public string NewEmail { get => _newEmail; set => SetProperty(ref _newEmail, value); }
    public string NewAddress { get => _newAddress; set => SetProperty(ref _newAddress, value); }

    public AsyncRelayCommand AddClientCommand { get; }
    public AsyncRelayCommand AddOrderCommand { get; }
    public AsyncRelayCommand AssignOrderCommand { get; }
    public AsyncRelayCommand UpdateStatusCommand { get; }

    public override async Task LoadAsync()
    {
        await using var db = DbContextFactory.Create();

        IQueryable<TransportOrder> query = db.TransportOrders
            .Include(o => o.Client)
            .Include(o => o.AssignedDriver)
            .Include(o => o.AssignedVehicle)
            .AsNoTracking();

        if (IsSofer)
            query = query.Where(o => o.AssignedDriverId == Session.UserId);

        var orders = await query.OrderByDescending(o => o.OrderId).ToListAsync();
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);

        if (IsManagerOrDispecer)
        {
            var clients = await db.Clients.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
            Clients.Clear();
            foreach (var c in clients) Clients.Add(c);
            SelectedClient ??= Clients.FirstOrDefault();

            var drivers = await db.Users
                .Include(u => u.Role)
                .Where(u => u.Role.RoleName == "Sofer" && u.IsActive)
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .ToListAsync();
            Drivers.Clear();
            foreach (var d in drivers) Drivers.Add(d);
            SelectedDriver ??= Drivers.FirstOrDefault();

            var vehicles = await db.Vehicles
                .Where(v => v.Status == "Disponibil")
                .AsNoTracking()
                .OrderBy(v => v.PlateNumber)
                .ToListAsync();
            AvailableVehicles.Clear();
            foreach (var v in vehicles) AvailableVehicles.Add(v);
            SelectedVehicle ??= AvailableVehicles.FirstOrDefault();
        }
    }

    private async Task AddClientAsync()
    {
        ClearMessages();
        if (!IsManagerOrDispecer)
        {
            ErrorMessage = "Acces interzis: doar Dispecerul sau Managerul pot adauga clienti.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewCompanyName) || string.IsNullOrWhiteSpace(NewCui) || string.IsNullOrWhiteSpace(NewContactPerson))
        {
            ErrorMessage = "Completati denumirea firmei, CUI si persoana de contact.";
            return;
        }

        var normalizedCui = NewCui.Trim().ToUpperInvariant();
        await using var db = DbContextFactory.Create();
        if (await db.Clients.AnyAsync(c => c.Cui == normalizedCui))
        {
            ErrorMessage = $"Exista deja un client inregistrat cu CUI '{normalizedCui}'.";
            return;
        }

        var client = new Client
        {
            CompanyName = NewCompanyName.Trim(),
            Cui = normalizedCui,
            ContactPerson = NewContactPerson.Trim(),
            Phone = string.IsNullOrWhiteSpace(NewPhone) ? "0700000000" : NewPhone.Trim(),
            Email = string.IsNullOrWhiteSpace(NewEmail) ? "contact@client.ro" : NewEmail.Trim(),
            Address = string.IsNullOrWhiteSpace(NewAddress) ? "Romania" : NewAddress.Trim()
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();

        NewCompanyName = NewCui = NewContactPerson = NewPhone = NewEmail = NewAddress = string.Empty;
        await LoadAsync();
        StatusMessage = $"Clientul '{client.CompanyName}' a fost inregistrat.";
    }

    private async Task AddOrderAsync()
    {
        ClearMessages();
        if (!IsManagerOrDispecer)
        {
            ErrorMessage = "Acces interzis: doar Dispecerul sau Managerul pot crea comenzi.";
            return;
        }

        if (SelectedClient is null || string.IsNullOrWhiteSpace(OriginAddress) || string.IsNullOrWhiteSpace(DestinationAddress) || string.IsNullOrWhiteSpace(CargoDescription))
        {
            ErrorMessage = "Selectati clientul si completati originea, destinatia si marfa.";
            return;
        }

        if (WeightKg <= 0 || AgreedPriceRon < 0)
        {
            ErrorMessage = "Greutatea trebuie sa fie pozitiva si tariful nu poate fi negativ.";
            return;
        }

        if (SelectedClient.HasOverdueBalance && IsDispecer)
        {
            ErrorMessage = "Atentie: Clientul are facturi restante! Este necesara aprobarea Managerului.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var nextId = (await db.TransportOrders.MaxAsync(o => (int?)o.OrderId) ?? 0) + 1;
        var order = new TransportOrder
        {
            OrderCode = $"CMD-2026-{nextId:000}",
            ClientId = SelectedClient.ClientId,
            OriginAddress = OriginAddress.Trim(),
            DestinationAddress = DestinationAddress.Trim(),
            CargoDescription = CargoDescription.Trim(),
            WeightKg = WeightKg,
            ScheduledPickup = DateTime.Now.AddHours(2),
            ScheduledDelivery = DateTime.Now.AddDays(1),
            Status = "Noua",
            AgreedPriceRon = AgreedPriceRon,
            CreatedByUserId = Session.UserId
        };

        db.TransportOrders.Add(order);
        await db.SaveChangesAsync();

        OriginAddress = DestinationAddress = CargoDescription = string.Empty;
        await LoadAsync();
        StatusMessage = $"Comanda {order.OrderCode} a fost creata.";
    }

    private async Task AssignOrderViaSpAsync()
    {
        if (SelectedOrder is null || SelectedDriver is null || SelectedVehicle is null) return;
        ClearMessages();

        await using var db = DbContextFactory.Create();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC sp_AssignOrderToDriver @OrderId={SelectedOrder.OrderId}, @DriverId={SelectedDriver.UserId}, @VehicleId={SelectedVehicle.VehicleId}");

        await LoadAsync();
        StatusMessage = $"Comanda {SelectedOrder.OrderCode} a fost alocata prin procedura stocata (tranzactie).";
    }

    private async Task UpdateOrderStatusAsync(object? param)
    {
        if (SelectedOrder is null || param is not string newStatus) return;
        ClearMessages();

        if (newStatus == "Anulata" && !IsManager)
        {
            ErrorMessage = "Acces interzis: doar Managerul poate anula o comanda.";
            return;
        }

        if (newStatus == "GataDeFacturat" && !IsManagerOrDispecer)
        {
            ErrorMessage = "Acces interzis: doar Dispecerul sau Managerul pot marca o comanda gata de facturat.";
            return;
        }

        await using var db = DbContextFactory.Create();
        var entity = await db.TransportOrders.FirstOrDefaultAsync(o => o.OrderId == SelectedOrder.OrderId);
        if (entity is null) return;

        entity.Status = newStatus;
        if (newStatus == "Livrata")
        {
            entity.ActualDelivery = DateTime.Now;
            if (entity.AssignedVehicleId.HasValue)
            {
                var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.VehicleId == entity.AssignedVehicleId.Value);
                if (vehicle is not null && vehicle.Status == "InCursa") vehicle.Status = "Disponibil";
            }
            if (entity.AssignedDriverId.HasValue)
            {
                var driver = await db.Users.FirstOrDefaultAsync(u => u.UserId == entity.AssignedDriverId.Value);
                if (driver is not null && driver.AvailabilityStatus == "InCursa") driver.AvailabilityStatus = "Liber";
            }
        }

        await db.SaveChangesAsync();
        await LoadAsync();
        StatusMessage = $"Statusul comenzii {entity.OrderCode} a fost actualizat la '{newStatus}'.";
    }
}
