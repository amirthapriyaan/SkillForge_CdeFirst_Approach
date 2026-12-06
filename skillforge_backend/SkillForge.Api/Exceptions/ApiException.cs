namespace SkillForge.Api.Exceptions;

public class ApiException : Exception
{
    public int StatusCode { get; }

    public string Title { get; }

    public ApiException(int statusCode, string title, string detail)
        : base(detail)
    {
        StatusCode = statusCode;
        Title = title;
    }
}
