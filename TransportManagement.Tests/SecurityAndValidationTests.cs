using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportManagement.App.Data;
using TransportManagement.App.Models;
using TransportManagement.App.Services;
using TransportManagement.App.ViewModels;
using Xunit;

namespace TransportManagement.Tests;

public class SecurityAndValidationTests
{
    [Theory]
    [InlineData("' OR '1'='1", "anything")]
    [InlineData("manager'--", "wrong")]
    [InlineData("'; DROP TABLE Users;--", "123456")]
    [InlineData("admin' UNION SELECT 1,2,3,4,5,6,7,8,9,10,11,12--", "test")]
    [InlineData("manager", "' OR '1'='1")]
    public async Task Login_BlocksSqlInjectionPayloads_AndPreservesUsersTable(string maliciousUser, string maliciousPass)
    {
        var auth = new AuthService();
        var (success, user, _) = await auth.LoginAsync(maliciousUser, maliciousPass);

        Assert.False(success);
        Assert.Null(user);

        // Verificam ca tabelul Users este intact (nu a fost executat niciun DROP/injectie)
        await using var db = DbContextFactory.Create();
        Assert.True(await db.Users.CountAsync() >= 5);
    }

    [Fact]
    public async Task ParameterizedEfCore_StoresSqlInjectionStringSafelyAsLiteral()
    {
        const string sqliPayload = "Test'); DELETE FROM Clients; --";
        const string tempCui = "RO99999888";

        await using var db = DbContextFactory.Create();
        var client = new Client
        {
            CompanyName = sqliPayload,
            Cui = tempCui,
            ContactPerson = "Test Sec",
            Phone = "0700000001",
            Email = "sec@test.ro",
            Address = "Bucuresti"
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();

        try
        {
            var fetched = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Cui == tempCui);
            Assert.NotNull(fetched);
            Assert.Equal(sqliPayload, fetched!.CompanyName);
            Assert.True(await db.Clients.CountAsync() >= 4);
        }
        finally
        {
            var toDelete = await db.Clients.FirstOrDefaultAsync(c => c.Cui == tempCui);
            if (toDelete is not null)
            {
                db.Clients.Remove(toDelete);
                await db.SaveChangesAsync();
            }
        }
    }

    [Fact]
    public async Task Rbac_SoferCannotAccessAdminOrFinancialCommands()
    {
        var auth = new AuthService();
        var (_, sofer, _) = await auth.LoginAsync("sofer1", "sofer123");
        Assert.NotNull(sofer);

        var session = new SessionService();
        session.SetUser(sofer!);

        var mainVm = new MainViewModel(session);
        Assert.DoesNotContain(mainVm.NavigationItems, item => item.Key == "invoices");

        var usersVm = new UsersRbacViewModel(session);
        Assert.False(usersVm.AddUserCommand.CanExecute(null));
        Assert.False(usersVm.ToggleActiveCommand.CanExecute(null));

        var fleetVm = new FleetViewModel(session);
        Assert.False(fleetVm.AddVehicleCommand.CanExecute(null));

        var invoicesVm = new InvoicesViewModel(session);
        Assert.False(invoicesVm.EmitInvoiceCommand.CanExecute(null));
    }

    [Fact]
    public async Task Rbac_DispecerCannotCreateUsersOrApproveFinancials()
    {
        var auth = new AuthService();
        var (_, dispecer, _) = await auth.LoginAsync("dispecer", "dispecer123");
        Assert.NotNull(dispecer);

        var session = new SessionService();
        session.SetUser(dispecer!);

        var usersVm = new UsersRbacViewModel(session);
        Assert.False(usersVm.AddUserCommand.CanExecute(null));

        var invoicesVm = new InvoicesViewModel(session);
        Assert.False(invoicesVm.EmitInvoiceCommand.CanExecute(null));
        Assert.False(invoicesVm.RecordPaymentCommand.CanExecute(null));

        var expensesVm = new ExpensesViewModel(session);
        Assert.False(expensesVm.ApproveCommand.CanExecute(null));
        Assert.False(expensesVm.RejectCommand.CanExecute(null));
    }

    [Fact]
    public async Task ChangePassword_RejectsWeakPasswords()
    {
        var auth = new AuthService();
        var (success, message) = await auth.ChangePasswordAsync(1, "manager123", "123");
        Assert.False(success);
        Assert.Contains("6 caractere", message);
    }

    [Fact]
    public async Task StoredProcedure_AssignOrderToDriver_RejectsVehicleInService()
    {
        await using var db = DbContextFactory.Create();
        var newOrder = await db.TransportOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Status == "Noua");
        var inServiceVehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Status == "InService");
        var driver = await db.Users.Include(u => u.Role).AsNoTracking().FirstOrDefaultAsync(u => u.Role.RoleName == "Sofer");

        Assert.NotNull(newOrder);
        Assert.NotNull(inServiceVehicle);
        Assert.NotNull(driver);

        var ex = await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_AssignOrderToDriver @OrderId={newOrder!.OrderId}, @DriverId={driver!.UserId}, @VehicleId={inServiceVehicle!.VehicleId}"));

        Assert.Equal(50002, ex.Number);
    }

    [Fact]
    public async Task Trigger_DriverTimeLogs_FlagsTachographViolationAutomatically()
    {
        await using var db = DbContextFactory.Create();
        var driver = await db.Users.Include(u => u.Role).AsNoTracking().FirstAsync(u => u.Role.RoleName == "Sofer");

        var testLog = new DriverTimeLog
        {
            DriverId = driver.UserId,
            LogDate = DateTime.Today.AddDays(-10),
            ShiftStart = new TimeSpan(6, 0, 0),
            ShiftEnd = new TimeSpan(18, 0, 0),
            DrivingHours = 10.5m,
            RestMinutes = 30,
            Notes = "TEST_TRIGGER_VIOLATION"
        };

        db.DriverTimeLogs.Add(testLog);
        await db.SaveChangesAsync();

        try
        {
            var reloaded = await db.DriverTimeLogs.AsNoTracking().FirstAsync(t => t.TimeLogId == testLog.TimeLogId);
            Assert.True(reloaded.HasViolation);
        }
        finally
        {
            var toRemove = await db.DriverTimeLogs.FirstOrDefaultAsync(t => t.TimeLogId == testLog.TimeLogId);
            if (toRemove is not null)
            {
                db.DriverTimeLogs.Remove(toRemove);
                await db.SaveChangesAsync();
            }
        }
    }

    [Theory]
    [InlineData("=CMD|' /C calc'!A0", "'=CMD|' /C calc'!A0")]
    [InlineData("+1+1", "'+1+1")]
    [InlineData("-2+3", "'-2+3")]
    [InlineData("@SUM(A1:A2)", "'@SUM(A1:A2)")]
    [InlineData("B-101-TRN", "B-101-TRN")]
    public void CsvSanitizer_NeutralizesExcelFormulaInjection(string input, string expected)
    {
        Assert.Equal(expected, FuelReportsViewModel.SanitizeCsvCell(input));
    }
}
