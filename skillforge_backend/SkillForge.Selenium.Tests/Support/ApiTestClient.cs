using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SkillForge.Selenium.Tests.Support;

internal sealed class ApiTestClient : IDisposable
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public ApiTestClient(TestSettings settings)
    {
        // The Development IIS Express profile uses the local ASP.NET development certificate.
        // This handler is isolated to the test client; it does not alter application TLS settings.
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        _client = new HttpClient(handler) { BaseAddress = new Uri(settings.ApiUrl, "/") };
    }

    public async Task<int> ApproveTeacherAsync(string email, string adminEmail, string adminPassword)
    {
        using var login = await _client.PostAsync("api/auth/login", JsonContent(new
        {
            email = adminEmail,
            password = adminPassword
        }));
        await EnsureSuccess(login, "Administrator login");
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        string token = loginJson.RootElement.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("Admin login response did not contain accessToken.");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var pending = await _client.GetAsync("api/admin/teachers/pending");
        await EnsureSuccess(pending, "Read pending teacher applications");
        using var pendingJson = JsonDocument.Parse(await pending.Content.ReadAsStringAsync());
        var teacher = pendingJson.RootElement.EnumerateArray().FirstOrDefault(item =>
            string.Equals(item.GetProperty("email").GetString(), email,
                StringComparison.OrdinalIgnoreCase));
        if (teacher.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException($"Teacher application '{email}' was not found in the pending queue.");

        int userId = teacher.GetProperty("userId").GetInt32();
        using var approval = await _client.PutAsync(
            $"api/admin/teachers/{userId}/approve",
            JsonContent(new { reviewNotes = "Approved by automated Selenium test setup." }));
        if (approval.StatusCode != HttpStatusCode.NoContent)
            await EnsureSuccess(approval, "Approve teacher application");
        return userId;
    }


    public async Task<int> CreatePublishedCourseAsync(
        string teacherEmail,
        string teacherPassword,
        string courseCode,
        string courseTitle)
    {
        using var teacherLogin = await _client.PostAsync("api/auth/login", JsonContent(new
        {
            email = teacherEmail,
            password = teacherPassword
        }));
        await EnsureSuccess(teacherLogin, "Teacher login for Student read-only test");
        using var teacherLoginJson = JsonDocument.Parse(await teacherLogin.Content.ReadAsStringAsync());
        string token = teacherLoginJson.RootElement.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("Teacher login response did not contain accessToken.");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var create = await _client.PostAsync("api/courses", JsonContent(new
        {
            courseCode,
            title = courseTitle,
            description = "Published course used to verify Student read-only controls.",
            categoryId = 1,
            credits = 3,
            durationHours = 24,
            difficultyLevel = "Beginner"
        }));
        await EnsureSuccess(create, "Create course for Student read-only test");
        using var createdJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        int courseId = createdJson.RootElement.GetProperty("courseId").GetInt32();

        using var publish = await _client.PutAsync($"api/courses/{courseId}", JsonContent(new
        {
            courseCode,
            title = courseTitle,
            description = "Published course used to verify Student read-only controls.",
            categoryId = 1,
            credits = 3,
            durationHours = 24,
            difficultyLevel = "Beginner",
            courseStatus = "Published"
        }));
        await EnsureSuccess(publish, "Publish course for Student read-only test");
        return courseId;
    }

    private StringContent JsonContent<T>(T value) =>
        new(JsonSerializer.Serialize(value, _json), Encoding.UTF8, "application/json");

    private static async Task EnsureSuccess(HttpResponseMessage response, string operation)
    {
        if (response.IsSuccessStatusCode) return;
        string body = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(
            $"{operation} failed with {(int)response.StatusCode} {response.ReasonPhrase}. Response: {body}");
    }

    public void Dispose() => _client.Dispose();
}
