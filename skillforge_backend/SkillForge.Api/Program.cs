
using System.Security.Claims;
using System.Text;
using System.Net;
using System.Threading.RateLimiting;
using SkillForge.Api.Configuration;
using SkillForge.Api.Constants;
using SkillForge.Api.Data;
using SkillForge.Api.Middleware;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Implementations;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Implementations;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1. Controllers and JSON Configuration
// --------------------------------------------------

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new UtcDateTimeJsonConverter()));

// --------------------------------------------------
// 2. Database Configuration
// --------------------------------------------------

string connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection must be configured.");

builder.Services.AddDbContext<SkillForgeDbContext>(options =>
    options.UseSqlServer(connectionString));

// --------------------------------------------------
// 3. CORS Configuration
// --------------------------------------------------

string[] allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

allowedOrigins = allowedOrigins
    .Where(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) &&
        (uri.Scheme == Uri.UriSchemeHttp ||
         uri.Scheme == Uri.UriSchemeHttps))
    .Select(origin => origin.TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (!builder.Environment.IsDevelopment() &&
    allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Configure trusted Cors:AllowedOrigins before starting outside Development.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

// Trust forwarded client/protocol information only from explicitly configured proxies.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    string[] trustedProxies = builder.Configuration
        .GetSection("ForwardedHeaders:KnownProxies")
        .Get<string[]>() ?? [];

    foreach (string proxy in trustedProxies)
    {
        if (IPAddress.TryParse(proxy, out IPAddress? address))
            options.KnownProxies.Add(address);
    }
});

// Protect public authentication endpoints from basic high-volume abuse.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AuthEndpoints", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// --------------------------------------------------
// 4. JWT Configuration
// --------------------------------------------------

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(
        options =>
            !string.IsNullOrWhiteSpace(options.SigningKey) &&
            Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
        "Jwt:SigningKey must contain at least 32 UTF-8 bytes.")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Issuer),
        "Jwt:Issuer is required.")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Audience),
        "Jwt:Audience is required.")
    .Validate(
        options => options.AccessTokenMinutes is >= 5 and <= 1440,
        "Jwt:AccessTokenMinutes must be between 5 and 1440.")
    .ValidateOnStart();

// --------------------------------------------------
// 5. Authentication
// --------------------------------------------------

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        JwtOptions jwt = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? new JwtOptions();

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,

                ValidateAudience = true,
                ValidAudience = jwt.Audience,

                ValidateIssuerSigningKey = true,

                IssuerSigningKey =
                    string.IsNullOrWhiteSpace(jwt.SigningKey)
                        ? new SymmetricSecurityKey(new byte[32])
                        : new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwt.SigningKey)),

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

        options.RequireHttpsMetadata =
            !builder.Environment.IsDevelopment();

        options.SaveToken = false;

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                string? idValue = context.Principal?
                    .FindFirstValue(ClaimTypes.NameIdentifier);

                string? tokenRole = context.Principal?
                    .FindFirstValue(ClaimTypes.Role);

                if (!int.TryParse(idValue, out int userId) ||
                    string.IsNullOrWhiteSpace(tokenRole))
                {
                    context.Fail(
                        "Invalid user identity in access token.");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<SkillForgeDbContext>();

                User? user = await db.Users
                    .AsNoTracking()
                    .Include(u => u.Role)
                    .Include(u => u.TeacherProfile)
                    .SingleOrDefaultAsync(
                        u => u.UserId == userId,
                        context.HttpContext.RequestAborted);

                if (user is null ||
                    user.AccountStatus != AccountStatuses.Active ||
                    !string.Equals(
                        user.Role.RoleName,
                        tokenRole,
                        StringComparison.Ordinal))
                {
                    context.Fail(
                        "Account unavailable or permissions changed.");
                    return;
                }

                if (user.Role.RoleName == RoleNames.Teacher &&
                    user.TeacherProfile?.ApprovalStatus !=
                    TeacherApprovalStatuses.Approved)
                {
                    context.Fail(
                        "Teacher approval is no longer valid.");
                }
            },

            OnChallenge = async context =>
            {
                context.HandleResponse();

                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;

                context.Response.ContentType =
                    "application/problem+json";

                await context.Response.WriteAsJsonAsync(
                    new Microsoft.AspNetCore.Mvc.ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "Unauthorized",
                        Detail = "A valid access token is required.",
                        Instance = context.Request.Path
                    });
            },

            OnForbidden = async context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;

                context.Response.ContentType =
                    "application/problem+json";

                await context.Response.WriteAsJsonAsync(
                    new Microsoft.AspNetCore.Mvc.ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Detail = "You do not have permission to perform this action.",
                        Instance = context.Request.Path
                    });
            }
        };
    });

// --------------------------------------------------
// 6. Authorization
// --------------------------------------------------

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy =
        new Microsoft.AspNetCore.Authorization
            .AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
});

// --------------------------------------------------
// 7. Dependency Injection
// --------------------------------------------------

builder.Services.AddSingleton<
    IPasswordHasher<User>,
    PasswordHasher<User>>();

builder.Services.AddScoped<
    IIdentityRepository,
    IdentityRepository>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.AddScoped<
    ICourseRepository,
    CourseRepository>();

builder.Services.AddScoped<
    ICategoryRepository,
    CategoryRepository>();

builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();

// --------------------------------------------------
// 8. Swagger Configuration
// --------------------------------------------------

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "SkillForge API",
            Version = "v1",
            Description =
                "SkillForge course management API with Student, Teacher and Admin roles."
        });

    options.AddSecurityDefinition(
        "Bearer",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description =
                "Enter your JWT access token. Swagger adds the Bearer prefix."
        });

    options.AddSecurityRequirement(
        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference =
                        new Microsoft.OpenApi.Models.OpenApiReference
                        {
                            Type =
                                Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                },
                Array.Empty<string>()
            }
        });
});

// --------------------------------------------------
// 9. Build Application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// 10. Forwarded Headers and Exception Middleware
// --------------------------------------------------

app.UseForwardedHeaders();
app.UseMiddleware<ApiExceptionMiddleware>();

// --------------------------------------------------
// 11. Swagger
// --------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "SkillForge API v1");

        options.RoutePrefix = "swagger";

        options.DocumentTitle =
            "SkillForge API Documentation";
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// --------------------------------------------------
// 12. Security Headers
// --------------------------------------------------

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] =
        "nosniff";

    context.Response.Headers["X-Frame-Options"] =
        "SAMEORIGIN";

    context.Response.Headers["Referrer-Policy"] =
        "strict-origin-when-cross-origin";

    context.Response.Headers["Permissions-Policy"] =
        "camera=(), microphone=(), geolocation=()";

    await next();
});

// --------------------------------------------------
// 13. Static React Frontend (IIS Express deployment)
// --------------------------------------------------

// When the React app is built with `npm run build:iis`, Vite writes the
// production bundle to this API project's wwwroot folder. IIS Express then
// serves the frontend and API from one origin. During development, the React
// Vite server can still be used independently.
app.UseDefaultFiles();
app.UseStaticFiles();

// --------------------------------------------------
// 14. HTTP Pipeline
// --------------------------------------------------

app.UseRouting();

app.UseRateLimiter();

app.UseCors("Frontend");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// Serve the React SPA for client-side routes while preserving real 404
// responses for unknown API/Swagger endpoints.
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api") ||
        context.Request.Path.StartsWithSegments("/swagger"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    string indexPath = Path.Combine(
        app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
        "index.html");

    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync(
            "The SkillForge frontend has not been built. Run `npm run build:iis` from skillforge_frontend.");
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexPath);
});

// --------------------------------------------------
// 15. Admin Operational Commands
// --------------------------------------------------

// These commands execute only when explicitly requested.
// They are not HTTP endpoints and do not run during normal startup.

bool provisionAdmin = args.Contains(
    "--provision-admin",
    StringComparer.OrdinalIgnoreCase);

bool resetAdminPassword = args.Contains(
    "--reset-admin-password",
    StringComparer.OrdinalIgnoreCase);

if (provisionAdmin && resetAdminPassword)
{
    throw new InvalidOperationException(
        "Run only one Admin operation at a time.");
}

// Create Admin only when explicitly requested.
if (provisionAdmin)
{
    await AdminProvisioner.ProvisionAsync(
        app.Services,
        app.Configuration);

    return;
}

// Reset the existing Admin password only when explicitly requested.
if (resetAdminPassword)
{
    await AdminPasswordResetter.ResetAsync(
        app.Services,
        app.Configuration);

    return;
}

// --------------------------------------------------
// 15. Normal Application Startup
// --------------------------------------------------

await app.RunAsync();

public partial class Program { }
