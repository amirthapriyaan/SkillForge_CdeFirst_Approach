using SkillForge.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    private readonly SkillForgeDbContext _db;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        SkillForgeDbContext db,
        ILogger<HealthController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            bool databaseAvailable = await _db.Database.CanConnectAsync(cancellationToken);
            if (!databaseAvailable)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Database unavailable",
                    Detail = "The API is running, but it cannot connect to the configured SQL Server database."
                });
            }

            return Ok(new
            {
                status = "Healthy",
                database = "Connected",
                checkedAtUtc = DateTime.UtcNow
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Health check could not connect to SQL Server.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Database unavailable",
                Detail = "The API is running, but the database health check failed."
            });
        }
    }
}
