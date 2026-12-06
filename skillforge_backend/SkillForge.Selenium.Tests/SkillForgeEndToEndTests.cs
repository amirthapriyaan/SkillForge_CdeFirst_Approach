using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SkillForge.Selenium.Tests.Pages;
using SkillForge.Selenium.Tests.Support;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SkillForge.Selenium.Tests;

public sealed class SkillForgeEndToEndTests : IDisposable
{
    private readonly TestSettings _settings = new();
    private readonly IWebDriver _driver;
    private readonly SkillForgePage _page;

    private const string TestPassword = "SkillForge!Test2026";

    public SkillForgeEndToEndTests()
    {
        _driver = BrowserFactory.Create(_settings);
        _page = new SkillForgePage(_driver, _settings.FrontendUrl);
    }

    [Fact(DisplayName = "Student can register, sign in, restore an authenticated session and sign out")]
    public void StudentRegistrationLoginSessionAndLogout()
    {
        string email = NewEmail("student");
        _page.RegisterStudent(email, TestPassword);
        _page.Login(email, TestPassword);

        // Reload verifies the client restores the JWT session through GET /api/auth/me.
        _driver.Navigate().Refresh();
        _page.WaitForUrl("/dashboard");
        _page.Visible(By.CssSelector(".top-user-copy"));
        Assert.Contains("Student", _driver.FindElement(By.CssSelector(".top-user-copy")).Text);

        _page.Logout();
        Assert.Contains("/login", _driver.Url, StringComparison.OrdinalIgnoreCase);
        _page.Open("/dashboard");
        _page.WaitForUrl("/login");
    }

    [Fact(DisplayName = "Student is restricted from teacher course-management screens")]
    public async Task StudentCannotUseCourseManagementControls()
    {
        string teacherEmail = NewEmail("readonlyteacher", "teacher");
        _page.RegisterTeacher(teacherEmail, TestPassword);

        using var api = new ApiTestClient(_settings);
        await api.ApproveTeacherAsync(teacherEmail, _settings.AdminEmail, _settings.AdminPassword);
        string courseCode = $"RO-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        string courseTitle = $"Read Only Course {Guid.NewGuid():N}"[..28];
        int courseId = await api.CreatePublishedCourseAsync(
            teacherEmail, TestPassword, courseCode, courseTitle);

        string studentEmail = NewEmail("studentreadonly");
        _page.RegisterStudent(studentEmail, TestPassword);
        _page.Login(studentEmail, TestPassword);

        Assert.Empty(_driver.FindElements(By.CssSelector("a[href='/courses/new']"))
            .Where(element => element.Displayed));

        _page.Open($"/courses/{courseId}");
        _page.WaitForText(courseTitle);
        Assert.Empty(_driver.FindElements(By.XPath("//a[contains(., 'Edit course')]"))
            .Where(element => element.Displayed));

        _page.Open("/courses");
        _page.WaitForText(courseTitle);
        Assert.Empty(_driver.FindElements(By.CssSelector(".card-actions a, .card-actions button"))
            .Where(element => element.Displayed));

        _page.Open("/courses/new");
        _page.WaitForUrl("/unauthorized");
        Assert.Contains("does not have permission", _driver.PageSource, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "Teacher can register, receive administrator approval and sign in")]
    public async Task TeacherRegistrationApprovalAndLogin()
    {
        string email = NewEmail("teacher", "teacher");
        _page.RegisterTeacher(email, TestPassword);

        using var api = new ApiTestClient(_settings);
        await api.ApproveTeacherAsync(email, _settings.AdminEmail, _settings.AdminPassword);

        _page.Login(email, TestPassword);
        Assert.Contains("Teacher", _driver.FindElement(By.CssSelector(".top-user-copy")).Text);
        Assert.NotEmpty(_driver.FindElements(By.CssSelector("a[href='/courses/new']"))
            .Where(element => element.Displayed));
    }

    [Fact(DisplayName = "Approved teacher can create, read, update and delete a course through the UI")]
    public async Task TeacherCanPerformCourseCrud()
    {
        string email = NewEmail("teachercrud", "teacher");
        _page.RegisterTeacher(email, TestPassword);

        using var api = new ApiTestClient(_settings);
        await api.ApproveTeacherAsync(email, _settings.AdminEmail, _settings.AdminPassword);
        _page.Login(email, TestPassword);

        _page.Click(By.CssSelector("a[href='/courses/new']"));
        _page.WaitForText("Create a new course");
        string code = $"SF-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
        string title = $"Selenium Course {Guid.NewGuid():N}"[..30];
        _page.Fill(By.Name("courseCode"), code);
        _page.Fill(By.Name("title"), title);
        _page.Fill(By.Name("description"), "Course created by the Selenium end-to-end test.");

        var category = new SelectElement(_page.Visible(By.Name("categoryId")));
        category.SelectByIndex(1);
        _page.Fill(By.Name("credits"), "3");
        _page.Fill(By.Name("durationHours"), "24");
        _page.Click(By.XPath("//button[contains(., 'Create course')]"));
        _page.WaitForText(title);
        Assert.Contains(code, _driver.PageSource);

        // Read and update the course through its details and edit screens.
        _page.Click(By.CssSelector("a[href*='/edit']"));
        _page.WaitForText("Refine your course");
        string updatedTitle = title + " Updated";
        _page.Fill(By.Name("title"), updatedTitle);
        new SelectElement(_page.Visible(By.Name("courseStatus"))).SelectByText("Published");
        _page.Click(By.XPath("//button[contains(., 'Save changes')]"));
        _page.WaitForText(updatedTitle);

        _page.Open("/courses");
        _page.WaitForText(updatedTitle);
        _page.Click(By.CssSelector($"button[aria-label='Delete {updatedTitle}']"));
        _page.WaitForText("Delete this course?");
        _page.Click(By.XPath("//section[@role='dialog']//button[normalize-space()='Delete course']"));
        new WebDriverWait(_driver, TimeSpan.FromSeconds(15)).Until(d =>
            !d.PageSource.Contains(updatedTitle, StringComparison.Ordinal));
        Assert.DoesNotContain(updatedTitle, _driver.PageSource);
    }

    private static string NewEmail(string prefix, string role = "student") =>
        $"{prefix}{Guid.NewGuid():N}"[..(prefix.Length + 12)] + $".{role}@skillforge.edu.com";

    public void Dispose()
    {
        try { _driver.Quit(); }
        finally { _driver.Dispose(); }
    }
}
