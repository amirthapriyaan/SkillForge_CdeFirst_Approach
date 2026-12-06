using System.Net.Mail;
using SkillForge.Api.Constants;
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Services.Implementations;

/// <summary>
/// Explicit, one-time provisioning for the initial SkillForge administrator.
/// This is intentionally not invoked during normal API startup.
/// </summary>
public static class AdminProvisioner
{
    public static async Task ProvisionAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        string email = configuration["AdminProvisioning:Email"]?.Trim().ToLowerInvariant()
            ?? throw new InvalidOperationException("Configure AdminProvisioning:Email before provisioning the initial Admin.");
        string? password = configuration["AdminProvisioning:Password"];
        string fullName = configuration["AdminProvisioning:FullName"]?.Trim()
            ?? "SkillForge System Administrator";

        if (!MailAddress.TryCreate(email, out MailAddress? parsedEmail) ||
            !string.Equals(parsedEmail.Address, email, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("AdminProvisioning:Email must be a valid email address.");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("Configure AdminProvisioning:Password in .NET User Secrets. It must contain at least 12 characters.");

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 120)
            throw new InvalidOperationException("AdminProvisioning:FullName must contain between 1 and 120 characters.");

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        SkillForgeDbContext context = scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();
        IPasswordHasher<User> hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        Role? adminRole = await context.Roles
            .SingleOrDefaultAsync(role => role.RoleName == RoleNames.Admin, cancellationToken);

        if (adminRole is null)
            throw new InvalidOperationException("The Admin role is missing. Apply the Code First migrations before provisioning an Admin.");

        bool adminAlreadyExists = await context.Users
            .AnyAsync(user => user.RoleId == adminRole.RoleId, cancellationToken);

        if (adminAlreadyExists)
            throw new InvalidOperationException("An Admin account already exists. Initial Admin provisioning is one-time and will not create or modify another account.");

        bool emailAlreadyExists = await context.Users
            .AnyAsync(user => user.Email == email, cancellationToken);

        if (emailAlreadyExists)
            throw new InvalidOperationException("The configured Admin email is already assigned to another account. Choose a different email address.");

        DateOnly dateOfBirth = DateOnly.TryParse(
            configuration["AdminProvisioning:DateOfBirth"], out DateOnly parsedDate)
                ? parsedDate
                : new DateOnly(1990, 1, 1);

        var admin = new User
        {
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            Email = email,
            PasswordHash = string.Empty,
            RoleId = adminRole.RoleId,
            Role = adminRole,
            AccountStatus = AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash = hasher.HashPassword(admin, password);
        await context.Users.AddAsync(admin, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        Console.WriteLine($"Initial SkillForge Admin account provisioned successfully for {email}.");
        Console.WriteLine("The password was stored as a secure password hash. Remove the provisioning password from User Secrets when finished.");
    }
}
