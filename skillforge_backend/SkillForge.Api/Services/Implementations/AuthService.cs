using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using SkillForge.Api.Configuration;
using SkillForge.Api.Constants;
using SkillForge.Api.Exceptions;
using SkillForge.Api.Models.DTOs.Auth;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace SkillForge.Api.Services.Implementations;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityRepository _repository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IIdentityRepository repository,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtOptions> jwtOptions)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<RegistrationResponseDto> RegisterAsync(
        RegisterRequestDto request)
    {
        ValidateCommonRegistration(request);

        string designation = request.Designation.Trim();
        if (designation is not RoleNames.Student and not RoleNames.Teacher)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Invalid designation",
                "Only Student and Teacher registrations are allowed.");
        }

        string email = NormalizeEmail(request.Email);

        if (designation == RoleNames.Student)
        {
            ValidateStudentEmailAddress(email);
            ValidateOptionalStudentProfile(request);
        }
        else
        {
            ValidateTeacherProfile(request);
        }

        User? existingUser = await _repository.GetUserByEmailAsync(email);
        if (existingUser is not null)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "Email already registered",
                "An account with this email address already exists.");
        }

        Role? role = await _repository.GetRoleByNameAsync(designation);
        if (role is null)
        {
            throw new InvalidOperationException(
                $"The {designation} role is missing from the Roles table.");
        }

        DateOnly dateOfBirth = request.DateOfBirth!.Value;
        if (dateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Invalid date of birth",
                "Date of birth must be earlier than today.");
        }

        bool isStudent = designation == RoleNames.Student;

        var user = new User
        {
            FullName = request.FullName.Trim(),
            DateOfBirth = dateOfBirth,
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim(),
            RoleId = role.RoleId,
            Role = role,
            AccountStatus = isStudent
                ? AccountStatuses.Active
                : AccountStatuses.PendingApproval,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        if (isStudent && HasCompleteStudentProfile(request))
        {
            var profile = new StudentProfile
            {
                StudentRegistrationNo = request.StudentRegistrationNo!.Trim(),
                InstitutionName = request.InstitutionName!.Trim(),
                Department = request.Department!.Trim(),
                ProgramName = request.ProgramName!.Trim(),
                CurrentYear = request.CurrentYear!.Value,
                AdmissionDate = request.AdmissionDate!.Value,
                ExpectedGraduationDate = request.ExpectedGraduationDate,
                CreatedAt = DateTime.UtcNow
            };

            user.StudentProfile = profile;
            profile.User = user;
        }
        else if (!isStudent)
        {
            var profile = new TeacherProfile
            {
                EmployeeNumber = CleanOptional(request.EmployeeNumber),
                Department = request.Department!.Trim(),
                AcademicTitle = CleanOptional(request.AcademicTitle),
                HighestQualification = request.HighestQualification!.Trim(),
                Specialization = request.Specialization!.Trim(),
                YearsOfExperience = request.YearsOfExperience!.Value,
                CurrentInstitution = CleanOptional(request.CurrentInstitution),
                ProfessionalSummary = CleanOptional(request.ProfessionalSummary),
                ApprovalStatus = TeacherApprovalStatuses.Pending,
                SubmittedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            user.TeacherProfile = profile;
            profile.User = user;
        }

        await _repository.AddUserAsync(user);

        return new RegistrationResponseDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Designation = designation,
            AccountStatus = user.AccountStatus,
            Message = isStudent
                ? "Student registration completed. You can now log in."
                : "Teacher application submitted. You can log in after Admin approval."
        };
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            throw InvalidCredentials();
        }

        string email = NormalizeEmail(request.Email);
        User? user = await _repository.GetUserByEmailAsync(email);

        // Keep invalid email and invalid password indistinguishable.
        if (user is null)
            throw InvalidCredentials();

        // Phase 2 sample accounts intentionally contain non-login placeholder hashes.
        // Reject them safely instead of passing arbitrary seed text to the hasher.
        if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
            user.PasswordHash.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase) ||
            user.PasswordHash.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
        {
            throw InvalidCredentials();
        }

        PasswordVerificationResult verification =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

        if (verification == PasswordVerificationResult.Failed)
            throw InvalidCredentials();

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        }

        if (user.AccountStatus == AccountStatuses.PendingApproval)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Approval pending",
                "Your Teacher application is awaiting Admin approval.");
        }

        if (user.AccountStatus != AccountStatuses.Active)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Account unavailable",
                "This account is not currently active. Contact the administrator.");
        }

        if (user.Role.RoleName == RoleNames.Teacher &&
            user.TeacherProfile?.ApprovalStatus != TeacherApprovalStatuses.Approved)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Approval pending",
                "Your Teacher application has not been approved.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync();

        return CreateTokenResponse(user);
    }

    public async Task<CurrentUserResponseDto> GetCurrentUserAsync(int userId)
    {
        if (userId <= 0)
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Invalid identity",
                "The authenticated user identifier is invalid.");

        User? user = await _repository.GetUserByIdAsync(userId);

        if (user is null || user.AccountStatus != AccountStatuses.Active)
        {
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Account unavailable",
                "The authenticated account no longer exists or is inactive.");
        }

        if (user.Role.RoleName == RoleNames.Teacher &&
            user.TeacherProfile?.ApprovalStatus != TeacherApprovalStatuses.Approved)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Teacher approval required",
                "This Teacher account has not been approved.");
        }

        return new CurrentUserResponseDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            DateOfBirth = user.DateOfBirth,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role.RoleName,
            AccountStatus = user.AccountStatus,
            TeacherApprovalStatus = user.TeacherProfile?.ApprovalStatus
        };
    }

    private LoginResponseDto CreateTokenResponse(User user)
    {
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(
            _jwtOptions.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.RoleName),
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return new LoginResponseDto
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            TokenType = "Bearer",
            ExpiresAtUtc = expiresAt,
            User = new CurrentUserResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                DateOfBirth = user.DateOfBirth,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.RoleName,
                AccountStatus = user.AccountStatus,
                TeacherApprovalStatus = user.TeacherProfile?.ApprovalStatus
            }
        };
    }

    private static void ValidateStudentEmailAddress(string email)
    {
        // Student accounts use the SkillForge-managed address convention:
        // <name>.student@skillforge.edu.com. This is an application registration
        // rule, not a claim that the domain itself proves a real-world identity.
        const string requiredSuffix = ".student@skillforge.edu.com";

        if (!email.EndsWith(requiredSuffix, StringComparison.OrdinalIgnoreCase) ||
            email.Length <= requiredSuffix.Length)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "SkillForge student email required",
                "Student accounts must use the format name.student@skillforge.edu.com.");
        }

        string namePart = email[..^requiredSuffix.Length];
        if (namePart.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Invalid SkillForge student email",
                "Use letters, numbers, dots, underscores or hyphens before .student@skillforge.edu.com.");
        }
    }

    private static void ValidateCommonRegistration(RegisterRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ApiException(400, "Invalid registration", "Full name is required.");

        if (request.DateOfBirth is null)
            throw new ApiException(400, "Invalid registration", "Date of birth is required.");

        if (string.IsNullOrWhiteSpace(request.Email) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                .IsValid(request.Email))
        {
            throw new ApiException(400, "Invalid registration", "A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8 ||
            request.Password.Length > 100)
        {
            throw new ApiException(400, "Invalid registration", "Password must contain between 8 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Designation))
            throw new ApiException(400, "Invalid registration", "Designation is required.");
    }

    private static void ValidateOptionalStudentProfile(RegisterRequestDto request)
    {
        bool anyStudentFieldProvided =
            !string.IsNullOrWhiteSpace(request.StudentRegistrationNo) ||
            !string.IsNullOrWhiteSpace(request.InstitutionName) ||
            !string.IsNullOrWhiteSpace(request.Department) ||
            !string.IsNullOrWhiteSpace(request.ProgramName) ||
            request.CurrentYear.HasValue ||
            request.AdmissionDate.HasValue ||
            request.ExpectedGraduationDate.HasValue;

        if (!anyStudentFieldProvided)
            return;

        if (!HasCompleteStudentProfile(request))
        {
            throw new ApiException(
                400,
                "Incomplete student profile",
                "If you provide student profile details, registration number, institution, department, program, current year and admission date must all be supplied.");
        }

        if (request.CurrentYear is < 1 or > 10)
            throw new ApiException(400, "Invalid student profile", "Current year must be between 1 and 10.");

        if (request.AdmissionDate!.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new ApiException(400, "Invalid student profile", "Admission date cannot be in the future.");

        if (request.ExpectedGraduationDate.HasValue &&
            request.ExpectedGraduationDate.Value < request.AdmissionDate.Value)
        {
            throw new ApiException(400, "Invalid student profile", "Expected graduation date cannot be earlier than admission date.");
        }
    }

    private static bool HasCompleteStudentProfile(RegisterRequestDto request)
    {
        return !string.IsNullOrWhiteSpace(request.StudentRegistrationNo) &&
               !string.IsNullOrWhiteSpace(request.InstitutionName) &&
               !string.IsNullOrWhiteSpace(request.Department) &&
               !string.IsNullOrWhiteSpace(request.ProgramName) &&
               request.CurrentYear.HasValue &&
               request.AdmissionDate.HasValue;
    }

    private static void ValidateTeacherProfile(RegisterRequestDto request)
    {
        string email = NormalizeEmail(request.Email);
        const string requiredSuffix = ".teacher@skillforge.edu.com";
        if (!email.EndsWith(requiredSuffix, StringComparison.OrdinalIgnoreCase) ||
            email.Length <= requiredSuffix.Length)
        {
            throw new ApiException(
                400,
                "SkillForge teacher email required",
                "Teacher accounts must use the format name.teacher@skillforge.edu.com.");
        }

        string namePart = email[..^requiredSuffix.Length];
        if (namePart.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')))
        {
            throw new ApiException(
                400,
                "Invalid SkillForge teacher email",
                "Use letters, numbers, dots, underscores or hyphens before .teacher@skillforge.edu.com.");
        }

        if (string.IsNullOrWhiteSpace(request.Department) ||
            string.IsNullOrWhiteSpace(request.HighestQualification) ||
            string.IsNullOrWhiteSpace(request.Specialization) ||
            !request.YearsOfExperience.HasValue)
        {
            throw new ApiException(
                400,
                "Incomplete Teacher application",
                "Department, highest qualification, specialization and years of experience are required for Admin review.");
        }

        if (request.YearsOfExperience.Value > 60)
            throw new ApiException(400, "Invalid Teacher application", "Years of experience cannot exceed 60.");
    }

    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ApiException InvalidCredentials() =>
        new(
            StatusCodes.Status401Unauthorized,
            "Invalid credentials",
            "The email address or password is incorrect.");
}
