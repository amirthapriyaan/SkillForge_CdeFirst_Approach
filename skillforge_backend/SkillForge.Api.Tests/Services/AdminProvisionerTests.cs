
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace SkillForge.Api.Tests.Services;

public sealed class AdminProvisionerTests
{
    [Fact]
    public async Task ProvisionAsync_CreatesAdminWithHashedPassword()
    {
        await using ServiceProvider provider = CreateProvider();
        await EnsureDatabaseCreated(provider);

        IConfiguration configuration = CreateConfiguration();

        await AdminProvisioner.ProvisionAsync(provider, configuration);

        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        SkillForgeDbContext db =
            scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();

        User admin = await db.Users
            .Include(x => x.Role)
            .SingleAsync();

        Assert.Equal("admin@skillforge.edu.com", admin.Email);
        Assert.Equal("Admin", admin.Role.RoleName);
        Assert.Equal("Active", admin.AccountStatus);

        Assert.NotEqual(
            "Strong-Admin-Password-2026!",
            admin.PasswordHash);

        PasswordVerificationResult verification =
            new PasswordHasher<User>().VerifyHashedPassword(
                admin,
                admin.PasswordHash,
                "Strong-Admin-Password-2026!");

        Assert.Equal(PasswordVerificationResult.Success, verification);
    }

    [Fact]
    public async Task ProvisionAsync_RefusesToCreateSecondAdmin()
    {
        await using ServiceProvider provider = CreateProvider();
        await EnsureDatabaseCreated(provider);

        IConfiguration configuration = CreateConfiguration();

        await AdminProvisioner.ProvisionAsync(provider, configuration);

        InvalidOperationException exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => AdminProvisioner.ProvisionAsync(provider, configuration));

        Assert.Contains(
            "already exists",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProvisionAsync_RejectsMissingOrShortPassword()
    {
        await using ServiceProvider provider = CreateProvider();
        await EnsureDatabaseCreated(provider);

        IConfiguration configuration =
            CreateConfiguration(password: "short");

        InvalidOperationException exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => AdminProvisioner.ProvisionAsync(provider, configuration));

        Assert.Contains("at least 12 characters", exception.Message);
    }

    [Fact]
    public async Task ResetAsync_ChangesPasswordForExistingAdminWithoutCreatingAnotherAccount()
    {
        await using ServiceProvider provider = CreateProvider();
        await EnsureDatabaseCreated(provider);

        await AdminProvisioner.ProvisionAsync(provider, CreateConfiguration());

        IConfiguration resetConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminProvisioning:Email"] = "admin@skillforge.edu.com",
                ["AdminProvisioning:ResetPassword"] = "New-Admin-Password-2026!"
            })
            .Build();

        await AdminPasswordResetter.ResetAsync(provider, resetConfiguration);

        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        SkillForgeDbContext db = scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();
        User admin = await db.Users.Include(user => user.Role).SingleAsync();

        Assert.Equal("Admin", admin.Role.RoleName);
        Assert.Equal("Active", admin.AccountStatus);
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.Equal(
            PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(
                admin, admin.PasswordHash, "New-Admin-Password-2026!"));
        Assert.Equal(
            PasswordVerificationResult.Failed,
            new PasswordHasher<User>().VerifyHashedPassword(
                admin, admin.PasswordHash, "Strong-Admin-Password-2026!"));
    }

    [Fact]
    public async Task ProvisionAsync_RejectsInvalidEmail()
    {
        await using ServiceProvider provider = CreateProvider();
        await EnsureDatabaseCreated(provider);

        IConfiguration configuration =
            CreateConfiguration(email: "not-an-email");

        InvalidOperationException exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => AdminProvisioner.ProvisionAsync(provider, configuration));

        Assert.Contains("valid email", exception.Message);
    }

    private static ServiceProvider CreateProvider()
    {
        string databaseName = Guid.NewGuid().ToString("N");

        var services = new ServiceCollection();

        services.AddDbContext<SkillForgeDbContext>(options =>
            options
                .UseInMemoryDatabase(databaseName)
                .AddInterceptors(new InMemoryRowVersionInterceptor()));

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        return services.BuildServiceProvider();
    }

    private static async Task EnsureDatabaseCreated(
        IServiceProvider provider)
    {
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        SkillForgeDbContext db =
            scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();

        await db.Database.EnsureCreatedAsync();
    }

    private static IConfiguration CreateConfiguration(
        string email = "admin@skillforge.edu.com",
        string password = "Strong-Admin-Password-2026!")
    {
        var values = new Dictionary<string, string?>
        {
            ["AdminProvisioning:Email"] = email,
            ["AdminProvisioning:Password"] = password,
            ["AdminProvisioning:FullName"] = "SkillForge Test Administrator",
            ["AdminProvisioning:DateOfBirth"] = "1990-01-01"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    // Test-only interceptor: simulates SQL Server RowVersion generation.
    private sealed class InMemoryRowVersionInterceptor
        : SaveChangesInterceptor
    {
        private static void SetRowVersions(DbContext? context)
        {
            if (context == null)
                return;

            foreach (var entry in context.ChangeTracker
                         .Entries<User>()
                         .Where(e =>
                             e.State == EntityState.Added ||
                             e.State == EntityState.Modified))
            {
                entry.Property<byte[]>(nameof(User.RowVersion)).CurrentValue =
                    BitConverter.GetBytes(DateTime.UtcNow.Ticks);
            }
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            SetRowVersions(eventData.Context);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            SetRowVersions(eventData.Context);
            return ValueTask.FromResult(result);
        }
    }
}
