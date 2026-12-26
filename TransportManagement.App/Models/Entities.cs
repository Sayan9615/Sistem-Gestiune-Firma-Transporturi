using System.ComponentModel.DataAnnotations;

namespace TransportManagement.App.Models;

public sealed class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public ICollection<User> Users { get; set; } = new List<User>();
}

public sealed class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public string? LicenseNumber { get; set; }
    public DateTime? LicenseExpiry { get; set; }
    public string AvailabilityStatus { get; set; } = "Liber";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Role Role { get; set; } = null!;
    public string RoleName => Role?.RoleName ?? string.Empty;
}

public sealed class LoginAuditLog
{
    public int LogId { get; set; }
    public int? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public DateTime LoginTime { get; set; } = DateTime.Now;
    public bool IsSuccess { get; set; }
    public string? Notes { get; set; }
    public User? User { get; set; }
}

public sealed class Vehicle
{
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int ManufactureYear { get; set; }
    public decimal CapacityKg { get; set; }
    public string FuelType { get; set; } = "Motorina";
    public string Status { get; set; } = "Disponibil";
    public decimal CurrentOdometerKm { get; set; }
    public DateTime ItpExpiry { get; set; }
    public DateTime RcaExpiry { get; set; }
    public DateTime? CascoExpiry { get; set; }
    public DateTime RovinietaExpiry { get; set; }

    public string DisplayName => $"{PlateNumber} ({Brand} {Model})";

    public string DocumentAlert
    {
        get
        {
            var soon = DateTime.Today.AddDays(30);
            var alerts = new List<string>();
            if (ItpExpiry <= soon) alerts.Add($"ITP: {ItpExpiry:dd.MM.yyyy}");
            if (RcaExpiry <= soon) alerts.Add($"RCA: {RcaExpiry:dd.MM.yyyy}");
            if (CascoExpiry.HasValue && CascoExpiry.Value <= soon) alerts.Add($"CASCO: {CascoExpiry.Value:dd.MM.yyyy}");
            if (RovinietaExpiry <= soon) alerts.Add($"Rovinieta: {RovinietaExpiry:dd.MM.yyyy}");
            return alerts.Count == 0 ? "OK" : string.Join(" | ", alerts);
        }
    }
}

public sealed class Client
{
    public int ClientId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Cui { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool HasOverdueBalance { get; set; }
}

public sealed class TransportOrder
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int? AssignedDriverId { get; set; }
    public int? AssignedVehicleId { get; set; }
    public string OriginAddress { get; set; } = string.Empty;
    public string DestinationAddress { get; set; } = string.Empty;
    public string CargoDescription { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public DateTime ScheduledPickup { get; set; }
    public DateTime ScheduledDelivery { get; set; }
    public DateTime? ActualDelivery { get; set; }
    public string Status { get; set; } = "Noua";
    public decimal AgreedPriceRon { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Client Client { get; set; } = null!;
    public User? AssignedDriver { get; set; }
    public Vehicle? AssignedVehicle { get; set; }
    public User CreatedByUser { get; set; } = null!;
}

public sealed class RoutePlan
{
    public int RouteId { get; set; }
    public int OrderId { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public string StartCity { get; set; } = string.Empty;
    public string EndCity { get; set; } = string.Empty;
    public string? Waypoints { get; set; }
    public decimal EstimatedDistanceKm { get; set; }
    public decimal EstimatedDurationHours { get; set; }
    public DateTime PlannedDeparture { get; set; }
    public DateTime PlannedArrival { get; set; }
    public string RouteStatus { get; set; } = "Planificata";

    public TransportOrder Order { get; set; } = null!;
}

public sealed class GpsTelemetry
{
    public int TelemetryId { get; set; }
    public int VehicleId { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal SpeedKmh { get; set; }
    public int HeadingDeg { get; set; }
    public string LocationLabel { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.Now;

    public Vehicle Vehicle { get; set; } = null!;
}

public sealed class FuelLog
{
    public int FuelLogId { get; set; }
    public int VehicleId { get; set; }
    public int DriverId { get; set; }
    public int? OrderId { get; set; }
    public DateTime RefuelDate { get; set; } = DateTime.Now;
    public decimal Liters { get; set; }
    public decimal PricePerLiter { get; set; }
    public decimal TotalCost { get; set; }
    public decimal OdometerKm { get; set; }
    public decimal DistanceSinceLastKm { get; set; }
    public string StationName { get; set; } = string.Empty;

    public Vehicle Vehicle { get; set; } = null!;
    public User Driver { get; set; } = null!;
    public TransportOrder? Order { get; set; }

    public decimal ConsumptionPer100Km =>
        DistanceSinceLastKm > 0 ? Math.Round((Liters / DistanceSinceLastKm) * 100m, 2) : 0m;
}

public sealed class MaintenanceRecord
{
    public int MaintenanceId { get; set; }
    public int VehicleId { get; set; }
    public int ReportedByUserId { get; set; }
    public string MaintenanceType { get; set; } = "Revizie";
    public string Urgency { get; set; } = "Medie";
    public string Description { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; } = DateTime.Today;
    public DateTime? CompletedDate { get; set; }
    public decimal CostRon { get; set; }
    public string Status { get; set; } = "Raportata";
    public int? ApprovedByUserId { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public User ReportedByUser { get; set; } = null!;
    public User? ApprovedByUser { get; set; }
}

public sealed class TransportDocument
{
    public int DocumentId { get; set; }
    public int OrderId { get; set; }
    public string DocumentType { get; set; } = "CMR";
    public string DocumentNumber { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? DeliveryNotes { get; set; }
    public int UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.Now;
    public bool IsValidated { get; set; }
    public int? ValidatedByUserId { get; set; }

    public TransportOrder Order { get; set; } = null!;
    public User UploadedByUser { get; set; } = null!;
    public User? ValidatedByUser { get; set; }
}

public sealed class DriverTimeLog
{
    public int TimeLogId { get; set; }
    public int DriverId { get; set; }
    public DateTime LogDate { get; set; } = DateTime.Today;
    public TimeSpan ShiftStart { get; set; }
    public TimeSpan? ShiftEnd { get; set; }
    public decimal DrivingHours { get; set; }
    public int RestMinutes { get; set; }
    public string? Notes { get; set; }
    public bool HasViolation { get; set; }

    public User Driver { get; set; } = null!;
}

public sealed class Incident
{
    public int IncidentId { get; set; }
    public int VehicleId { get; set; }
    public int DriverId { get; set; }
    public int? OrderId { get; set; }
    public string IncidentType { get; set; } = "Blocaj";
    public DateTime IncidentDate { get; set; } = DateTime.Now;
    public string Location { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal FineOrDamageCostRon { get; set; }
    public string InsuranceClaimStatus { get; set; } = "FaraDosar";
    public string Status { get; set; } = "Nou";
    public int? HandledByUserId { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public User Driver { get; set; } = null!;
    public TransportOrder? Order { get; set; }
    public User? HandledByUser { get; set; }
}

public sealed class TripExpense
{
    public int ExpenseId { get; set; }
    public int OrderId { get; set; }
    public int DriverId { get; set; }
    public string ExpenseType { get; set; } = "Parcare";
    public decimal AmountRon { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; } = DateTime.Today;
    public string Status { get; set; } = "InAsteptare";
    public int? VerifiedByUserId { get; set; }
    public int? ApprovedByUserId { get; set; }

    public TransportOrder Order { get; set; } = null!;
    public User Driver { get; set; } = null!;
    public User? VerifiedByUser { get; set; }
    public User? ApprovedByUser { get; set; }
}

public sealed class Invoice
{
    public int InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int OrderId { get; set; }
    public int ClientId { get; set; }
    public DateTime IssueDate { get; set; } = DateTime.Today;
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(30);
    public decimal SubtotalRon { get; set; }
    public decimal VatAmountRon { get; set; }
    public decimal TotalAmountRon { get; set; }
    public decimal PaidAmountRon { get; set; }
    public string PaymentStatus { get; set; } = "Emisa";
    public int IssuedByUserId { get; set; }

    public TransportOrder Order { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User IssuedByUser { get; set; } = null!;
    public decimal RemainingAmountRon => Math.Max(0, TotalAmountRon - PaidAmountRon);
}

public sealed class Notification
{
    public int NotificationId { get; set; }
    public int SenderUserId { get; set; }
    public int? RecipientUserId { get; set; }
    public int? RecipientRoleId { get; set; }
    public string Priority { get; set; } = "Normal";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public User SenderUser { get; set; } = null!;
    public User? RecipientUser { get; set; }
    public Role? RecipientRole { get; set; }

    public string AudienceLabel =>
        RecipientUser != null ? RecipientUser.FullName :
        RecipientRole != null ? $"Rol: {RecipientRole.RoleName}" :
        "Toata firma";
}
