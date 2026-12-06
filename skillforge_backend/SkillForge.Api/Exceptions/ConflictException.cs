using Microsoft.AspNetCore.Http;

namespace SkillForge.Api.Exceptions;

public sealed class ConflictException : ApiException
{
    public ConflictException(string detail)
        : base(StatusCodes.Status409Conflict, "Request conflict", detail)
    {
    }
}
