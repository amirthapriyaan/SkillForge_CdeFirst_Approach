using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;

namespace SkillForge.Selenium.Tests.Support;

internal static class BrowserFactory
{
    public static IWebDriver Create(TestSettings settings)
    {
        if (settings.Browser.Equals("edge", StringComparison.OrdinalIgnoreCase))
        {
            var options = new EdgeOptions();
            if (settings.Headless) options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1440,1000");
            options.AddArgument("--ignore-certificate-errors");
            options.AddArgument("--disable-gpu");
            return new EdgeDriver(options); // Selenium Manager resolves the matching driver.
        }

        if (!settings.Browser.Equals("chrome", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("SKILLFORGE_BROWSER must be 'chrome' or 'edge'.");

        var chrome = new ChromeOptions();
        if (settings.Headless) chrome.AddArgument("--headless=new");
        chrome.AddArgument("--window-size=1440,1000");
        chrome.AddArgument("--ignore-certificate-errors");
        chrome.AddArgument("--disable-gpu");
        chrome.AddArgument("--no-sandbox");
        return new ChromeDriver(chrome); // Selenium Manager resolves the matching driver.
    }
}
