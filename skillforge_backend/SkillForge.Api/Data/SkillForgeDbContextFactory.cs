using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SkillForge.Api.Data;

/// <summary>Allows EF Core tooling to create the context without running startup
/// application startup tasks such as Admin provisioning while generating migrations.
/// </summary>
public sealed class SkillForgeDbContextFactory : IDesignTimeDbContextFactory<SkillForgeDbContext>
{
    public SkillForgeDbContext CreateDbContext(string[] args)
    {
        string environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        string basePath = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(basePath, "appsettings.json")))
        {
            string nestedProjectPath = Path.Combine(basePath, "SkillForge.Api");
            if (File.Exists(Path.Combine(nestedProjectPath, "appsettings.json")))
                basePath = nestedProjectPath;
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        string connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        var options = new DbContextOptionsBuilder<SkillForgeDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new SkillForgeDbContext(options);
    }
}
