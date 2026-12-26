namespace TransportManagement.App.Models;

public sealed class FuelConsumptionReportRow
{
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public int RefuelCount { get; set; }
    public decimal TotalLiters { get; set; }
    public decimal TotalDistanceKm { get; set; }
    public decimal TotalCostRon { get; set; }
    public decimal AvgConsumptionPer100Km { get; set; }
}

public sealed class DriverPerformanceKpiRow
{
    public int DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public string AvailabilityStatus { get; set; } = string.Empty;
    public int TotalOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int OnTimeOrders { get; set; }
    public int IncidentCount { get; set; }
    public decimal TotalDrivingHours { get; set; }
    public int TachographViolations { get; set; }

    public decimal OnTimeRatePercent =>
        CompletedOrders > 0 ? Math.Round((decimal)OnTimeOrders / CompletedOrders * 100m, 1) : 100m;

    public int PerformanceScore
    {
        get
        {
            var score = (int)Math.Round(OnTimeRatePercent) - (IncidentCount * 10) - (TachographViolations * 8);
            return Math.Clamp(score, 0, 100);
        }
    }
}

public sealed class OrderProfitabilityRow
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal RevenueRon { get; set; }
    public decimal FuelCostRon { get; set; }
    public decimal ApprovedExpensesRon { get; set; }
    public decimal NetProfitRon { get; set; }
}
