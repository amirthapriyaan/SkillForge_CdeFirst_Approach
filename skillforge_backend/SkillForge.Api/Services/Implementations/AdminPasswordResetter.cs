using System.Net.Mail;
using SkillForge.Api.Constants;
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Services.Implementations;

/// <summary>
/// Local, explicit operational command for resetting the password of an
/// already-provisioned Admin. This is never exposed as an HTTP endpoint and
/// is not executed during normal application startup.
/// </summary>
public static class AdminPasswordResetter
{
    public static async Task ResetAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        string email = configuration["AdminProvisioning:Email"]?.Trim().ToLowerInvariant()
            ?? throw new InvalidOperationException(
                "Configure AdminProvisioning:Email in .NET User Secrets before resetting the Admin password.");

        if (!MailAddress.TryCreate(email, out MailAddress? parsedEmail) ||
            !string.Equals(parsedEmail.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "AdminProvisioning:Email must be a valid email address.");
        }

        string? newPassword = configuration["AdminProvisioning:ResetPassword"];
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 12)
        {
            throw new InvalidOperationException(
                "Configure AdminProvisioning:ResetPassword in .NET User Secrets. It must contain at least 12 characters.");
        }

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        SkillForgeDbContext db = scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();
        IPasswordHasher<User> hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        User? admin = await db.Users
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

        if (admin is null || admin.Role.RoleName != RoleNames.Admin)
        {
            throw new InvalidOperationException(
                $"No existing Admin account was found for '{email}'. This command does not create accounts.");
        }

        if (admin.AccountStatus != AccountStatuses.Active)
        {
            throw new InvalidOperationException(
                "The existing Admin account is not Active. Resolve its account status separately before resetting its password.");
        }

        admin.PasswordHash = hasher.HashPassword(admin, newPassword);
        admin.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        Console.WriteLine($"Password reset successfully for the existing Admin account '{email}'.");
        Console.WriteLine("The password was stored as an ASP.NET Core PasswordHasher hash.");
        Console.WriteLine("Remove AdminProvisioning:ResetPassword from User Secrets now.");
    }
}
