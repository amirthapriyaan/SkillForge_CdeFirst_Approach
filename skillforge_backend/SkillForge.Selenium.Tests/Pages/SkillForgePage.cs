using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SkillForge.Selenium.Tests.Pages;

internal sealed class SkillForgePage
{
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;
    private readonly Uri _frontendUrl;

    public SkillForgePage(IWebDriver driver, Uri frontendUrl)
    {
        _driver = driver;
        _frontendUrl = frontendUrl;
        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(15));
    }

    public void Open(string path) => _driver.Navigate().GoToUrl(new Uri(_frontendUrl, path));

    public IWebElement Visible(By by) => _wait.Until(d =>
    {
        var element = d.FindElement(by);
        return element.Displayed && element.Enabled ? element : null;
    })!;

    public void WaitForText(string text) => _wait.Until(d => d.PageSource.Contains(text, StringComparison.OrdinalIgnoreCase));
    public void WaitForUrl(string fragment) => _wait.Until(d => d.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase));

    public void Fill(By by, string value)
    {
        var input = Visible(by);
        input.Clear();
        input.SendKeys(value);
    }

    public void Click(By by) => Visible(by).Click();

    public void RegisterStudent(string email, string password)
    {
        Open("/register");
        Fill(By.Name("fullName"), "Selenium Student");
        Fill(By.Name("dateOfBirth"), "2002-05-14");
        Fill(By.Name("email"), email);
        Fill(By.Name("password"), password);
        Click(By.XPath("//button[contains(., 'Create student account')]"));
        WaitForText("Your student account is ready");
    }

    public void RegisterTeacher(string email, string password)
    {
        Open("/register");
        Click(By.XPath("//button[normalize-space()='Teacher']"));
        Fill(By.Name("fullName"), "Selenium Teacher");
        Fill(By.Name("dateOfBirth"), "1988-04-12");
        Fill(By.Name("email"), email);
        Fill(By.Name("password"), password);
        Fill(By.Name("department"), "Computer Science");
        Fill(By.Name("academicTitle"), "Assistant Professor");
        Fill(By.Name("highestQualification"), "M.E. Computer Science");
        Fill(By.Name("specialization"), "Software Engineering");
        Fill(By.Name("yearsOfExperience"), "5");
        Fill(By.Name("currentInstitution"), "SkillForge Test Institute");
        Click(By.XPath("//button[contains(., 'Create teacher account')]"));
        WaitForText("Your account will become active after approval");
    }

    public void Login(string email, string password)
    {
        Open("/login");
        Fill(By.Name("email"), email);
        Fill(By.Name("password"), password);
        Click(By.XPath("//button[contains(., 'Sign in')]"));
        WaitForUrl("/dashboard");
        Visible(By.CssSelector(".top-user-copy"));
    }

    public void Logout()
    {
        Click(By.XPath("//button[contains(@class,'signout-link')]"));
        WaitForUrl("/login");
    }
}
