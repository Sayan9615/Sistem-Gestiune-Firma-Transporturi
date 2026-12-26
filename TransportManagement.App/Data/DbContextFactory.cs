using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace TransportManagement.App.Data;

public static class DbContextFactory
{
    private static readonly string ConnectionString = LoadConnectionString();

    private static string LoadConnectionString()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        return config.GetConnectionString("DefaultConnection")
               ?? "Server=.\\SQLEXPRESS;Database=TransportManagementDB;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    public static TransportDbContext Create()
    {
        var options = new DbContextOptionsBuilder<TransportDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        return new TransportDbContext(options);
    }
}
