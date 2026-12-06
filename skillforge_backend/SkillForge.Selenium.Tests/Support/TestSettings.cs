namespace SkillForge.Selenium.Tests.Support;

internal sealed class TestSettings
{
    public Uri FrontendUrl { get; } = new(
        Environment.GetEnvironmentVariable("SKILLFORGE_FRONTEND_URL") ?? "https://localhost:44350");

    public Uri ApiUrl { get; } = new(
        Environment.GetEnvironmentVariable("SKILLFORGE_API_URL") ?? "https://localhost:44350");

    public string AdminEmail => Required("SKILLFORGE_ADMIN_EMAIL");
    public string AdminPassword => Required("SKILLFORGE_ADMIN_PASSWORD");

    public string Browser => Environment.GetEnvironmentVariable("SKILLFORGE_BROWSER") ?? "chrome";
    public bool Headless => !string.Equals(
        Environment.GetEnvironmentVariable("SKILLFORGE_HEADLESS"), "false",
        StringComparison.OrdinalIgnoreCase);

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException(
            $"Set the {name} environment variable before running Selenium tests. " +
            "Do not place administrator credentials in source control.");
}
