using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Models;

namespace TransportManagement.App.Data;

public sealed class TransportDbContext : DbContext
{
    public TransportDbContext(DbContextOptions<TransportDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LoginAuditLog> LoginAuditLogs => Set<LoginAuditLog>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<TransportOrder> TransportOrders => Set<TransportOrder>();
    public DbSet<RoutePlan> Routes => Set<RoutePlan>();
    public DbSet<GpsTelemetry> GpsTelemetry => Set<GpsTelemetry>();
    public DbSet<FuelLog> FuelLogs => Set<FuelLog>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<TransportDocument> TransportDocuments => Set<TransportDocument>();
    public DbSet<DriverTimeLog> DriverTimeLogs => Set<DriverTimeLog>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<TripExpense> TripExpenses => Set<TripExpense>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // SQL Views (Keyless)
    public DbSet<FuelConsumptionReportRow> FuelConsumptionReport => Set<FuelConsumptionReportRow>();
    public DbSet<DriverPerformanceKpiRow> DriverPerformanceKpis => Set<DriverPerformanceKpiRow>();
    public DbSet<OrderProfitabilityRow> OrderProfitability => Set<OrderProfitabilityRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(x => x.RoleId);
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.UserId);
            e.Ignore(x => x.RoleName);
            e.HasOne(x => x.Role).WithMany(r => r.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LoginAuditLog>(e =>
        {
            e.ToTable("LoginAuditLogs");
            e.HasKey(x => x.LogId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vehicle>(e =>
        {
            e.ToTable("Vehicles");
            e.HasKey(x => x.VehicleId);
            e.Ignore(x => x.DisplayName);
            e.Ignore(x => x.DocumentAlert);
            e.Property(x => x.CapacityKg).HasPrecision(10, 2);
            e.Property(x => x.CurrentOdometerKm).HasPrecision(12, 1);
        });

        modelBuilder.Entity<Client>(e =>
        {
            e.ToTable("Clients");
            e.HasKey(x => x.ClientId);
        });

        modelBuilder.Entity<TransportOrder>(e =>
        {
            e.ToTable("TransportOrders");
            e.HasKey(x => x.OrderId);
            e.Property(x => x.WeightKg).HasPrecision(10, 2);
            e.Property(x => x.AgreedPriceRon).HasPrecision(12, 2);
            e.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedDriver).WithMany().HasForeignKey(x => x.AssignedDriverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedVehicle).WithMany().HasForeignKey(x => x.AssignedVehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoutePlan>(e =>
        {
            e.ToTable("Routes");
            e.HasKey(x => x.RouteId);
            e.Property(x => x.EstimatedDistanceKm).HasPrecision(10, 2);
            e.Property(x => x.EstimatedDurationHours).HasPrecision(6, 2);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GpsTelemetry>(e =>
        {
            e.ToTable("GpsTelemetry");
            e.HasKey(x => x.TelemetryId);
            e.Property(x => x.Latitude).HasPrecision(9, 6);
            e.Property(x => x.Longitude).HasPrecision(9, 6);
            e.Property(x => x.SpeedKmh).HasPrecision(6, 2);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FuelLog>(e =>
        {
            e.ToTable("FuelLogs");
            e.HasKey(x => x.FuelLogId);
            e.Ignore(x => x.ConsumptionPer100Km);
            e.Property(x => x.Liters).HasPrecision(8, 2);
            e.Property(x => x.PricePerLiter).HasPrecision(8, 2);
            e.Property(x => x.TotalCost).HasPrecision(12, 2).ValueGeneratedOnAddOrUpdate();
            e.Property(x => x.OdometerKm).HasPrecision(12, 1);
            e.Property(x => x.DistanceSinceLastKm).HasPrecision(10, 1);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaintenanceRecord>(e =>
        {
            e.ToTable("MaintenanceRecords", tb => tb.HasTrigger("trg_Maintenance_SyncVehicleStatus"));
            e.HasKey(x => x.MaintenanceId);
            e.Property(x => x.CostRon).HasPrecision(12, 2);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReportedByUser).WithMany().HasForeignKey(x => x.ReportedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ApprovedByUser).WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransportDocument>(e =>
        {
            e.ToTable("TransportDocuments");
            e.HasKey(x => x.DocumentId);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.UploadedByUser).WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ValidatedByUser).WithMany().HasForeignKey(x => x.ValidatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DriverTimeLog>(e =>
        {
            e.ToTable("DriverTimeLogs", tb => tb.HasTrigger("trg_DriverTimeLogs_CheckViolation"));
            e.HasKey(x => x.TimeLogId);
            e.Property(x => x.DrivingHours).HasPrecision(4, 2);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Incident>(e =>
        {
            e.ToTable("Incidents");
            e.HasKey(x => x.IncidentId);
            e.Property(x => x.FineOrDamageCostRon).HasPrecision(12, 2);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HandledByUser).WithMany().HasForeignKey(x => x.HandledByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TripExpense>(e =>
        {
            e.ToTable("TripExpenses");
            e.HasKey(x => x.ExpenseId);
            e.Property(x => x.AmountRon).HasPrecision(10, 2);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VerifiedByUser).WithMany().HasForeignKey(x => x.VerifiedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ApprovedByUser).WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Invoice>(e =>
        {
            e.ToTable("Invoices", tb => tb.HasTrigger("trg_Invoices_SyncClientOverdue"));
            e.HasKey(x => x.InvoiceId);
            e.Ignore(x => x.RemainingAmountRon);
            e.Property(x => x.SubtotalRon).HasPrecision(12, 2);
            e.Property(x => x.VatAmountRon).HasPrecision(12, 2);
            e.Property(x => x.TotalAmountRon).HasPrecision(12, 2).ValueGeneratedOnAddOrUpdate();
            e.Property(x => x.PaidAmountRon).HasPrecision(12, 2);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.IssuedByUser).WithMany().HasForeignKey(x => x.IssuedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("Notifications");
            e.HasKey(x => x.NotificationId);
            e.Ignore(x => x.AudienceLabel);
            e.HasOne(x => x.SenderUser).WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecipientUser).WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecipientRole).WithMany().HasForeignKey(x => x.RecipientRoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FuelConsumptionReportRow>(e =>
        {
            e.HasNoKey();
            e.ToView("vw_FuelConsumptionReport");
            e.Property(x => x.TotalLiters).HasPrecision(12, 2);
            e.Property(x => x.TotalDistanceKm).HasPrecision(12, 1);
            e.Property(x => x.TotalCostRon).HasPrecision(14, 2);
            e.Property(x => x.AvgConsumptionPer100Km).HasPrecision(6, 2);
        });

        modelBuilder.Entity<DriverPerformanceKpiRow>(e =>
        {
            e.HasNoKey();
            e.ToView("vw_DriverPerformanceKPI");
            e.Ignore(x => x.OnTimeRatePercent);
            e.Ignore(x => x.PerformanceScore);
            e.Property(x => x.TotalDrivingHours).HasPrecision(10, 2);
        });

        modelBuilder.Entity<OrderProfitabilityRow>(e =>
        {
            e.HasNoKey();
            e.ToView("vw_OrderProfitability");
            e.Property(x => x.RevenueRon).HasPrecision(12, 2);
            e.Property(x => x.FuelCostRon).HasPrecision(12, 2);
            e.Property(x => x.ApprovedExpensesRon).HasPrecision(12, 2);
            e.Property(x => x.NetProfitRon).HasPrecision(12, 2);
        });
    }
}
