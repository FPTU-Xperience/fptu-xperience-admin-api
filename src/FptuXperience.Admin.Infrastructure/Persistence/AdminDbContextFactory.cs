using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FptuXperience.Admin.Infrastructure.Persistence;

public sealed class AdminDbContextFactory : IDesignTimeDbContextFactory<AdminDbContext>
{
    public AdminDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var apiDirectory = Path.GetFullPath(Path.Combine(
            Directory.GetCurrentDirectory(), "src", "FptuXperience.Admin.Api"));
        if (!Directory.Exists(apiDirectory))
        {
            apiDirectory = Path.GetFullPath(Path.Combine(
                Directory.GetCurrentDirectory(), "..", "FptuXperience.Admin.Api"));
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
        var options = new DbContextOptionsBuilder<AdminDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AdminDbContext(options);
    }
}
