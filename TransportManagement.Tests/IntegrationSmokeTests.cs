using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Services;
using TransportManagement.App.ViewModels;
using Xunit;

namespace TransportManagement.Tests;

public class IntegrationSmokeTests
{
    [Theory]
    [InlineData("manager", "manager123", "Manager")]
    [InlineData("dispecer", "dispecer123", "Dispecer")]
    [InlineData("sofer1", "sofer123", "Sofer")]
    public async Task Login_WithValidDemoAccount_Succeeds(string username, string password, string expectedRole)
    {
        var auth = new AuthService();
        var (success, user, _) = await auth.LoginAsync(username, password);
        Assert.True(success);
        Assert.NotNull(user);
        Assert.Equal(expectedRole, user!.Role.RoleName);
    }

    [Fact]
    public async Task Login_WithWrongPassword_FailsAndLogsAudit()
    {
        var auth = new AuthService();
        var (success, user, _) = await auth.LoginAsync("manager", "wrongpass");
        Assert.False(success);
        Assert.Null(user);

        await using var db = DbContextFactory.Create();
        var hasFailedLog = await db.LoginAuditLogs.AnyAsync(l => l.Username == "manager" && !l.IsSuccess);
        Assert.True(hasFailedLog);
    }

    [Fact]
    public async Task DbContext_ReadsAllTablesAndViews_WithoutMappingErrors()
    {
        await using var db = DbContextFactory.Create();
        Assert.True(await db.Roles.CountAsync() >= 3);
        Assert.True(await db.Users.CountAsync() >= 5);
        Assert.True(await db.Vehicles.CountAsync() >= 4);
        Assert.True(await db.Clients.CountAsync() >= 3);
        Assert.True(await db.TransportOrders.CountAsync() >= 5);
        Assert.True(await db.Routes.CountAsync() >= 4);
        Assert.True(await db.GpsTelemetry.CountAsync() >= 4);
        Assert.True(await db.FuelLogs.CountAsync() >= 4);
        Assert.True(await db.MaintenanceRecords.CountAsync() >= 3);
        Assert.True(await db.TransportDocuments.CountAsync() >= 3);
        Assert.True(await db.DriverTimeLogs.CountAsync() >= 3);
        Assert.True(await db.Incidents.CountAsync() >= 2);
        Assert.True(await db.TripExpenses.CountAsync() >= 4);
        Assert.True(await db.Invoices.CountAsync() >= 1);
        Assert.True(await db.Notifications.CountAsync() >= 3);

        // SQL Views
        Assert.True(await db.FuelConsumptionReport.CountAsync() >= 4);
        Assert.True(await db.DriverPerformanceKpis.CountAsync() >= 3);
        Assert.True(await db.OrderProfitability.CountAsync() >= 5);
    }

    [Theory]
    [InlineData("manager", "manager123")]
    [InlineData("dispecer", "dispecer123")]
    [InlineData("sofer1", "sofer123")]
    public async Task AllModuleViewModels_LoadAsync_SucceedForRole(string username, string password)
    {
        var auth = new AuthService();
        var (_, user, _) = await auth.LoginAsync(username, password);
        Assert.NotNull(user);

        var session = new SessionService();
        session.SetUser(user!);

        BaseModuleViewModel[] vms =
        [
            new DashboardKpiViewModel(session),
            new OrdersClientsViewModel(session),
            new RoutesViewModel(session),
            new FleetViewModel(session),
            new GpsMonitorViewModel(session),
            new FuelReportsViewModel(session),
            new MaintenanceViewModel(session),
            new DocumentsViewModel(session),
            new DriverHoursViewModel(session),
            new IncidentsViewModel(session),
            new ExpensesViewModel(session),
            new InvoicesViewModel(session),
            new NotificationsViewModel(session),
            new UsersRbacViewModel(session)
        ];

        foreach (var vm in vms)
        {
            await vm.LoadAsync();
            Assert.True(string.IsNullOrEmpty(vm.ErrorMessage), $"VM {vm.Title} failed: {vm.ErrorMessage}");
        }
    }
}
