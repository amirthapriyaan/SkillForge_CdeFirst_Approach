# SkillForge Selenium UI Tests

This project contains browser-based end-to-end tests written in **C#, xUnit and Selenium WebDriver**. Selenium Manager (included with Selenium 4) resolves the matching ChromeDriver or EdgeDriver automatically.

## Scenarios covered

1. Student registration, login, authenticated-session restoration after browser refresh, logout, and protected-route redirection.
2. Student read-only access: the test creates and publishes a teacher-owned course, verifies that Students do not see create, edit or delete controls in the browser, and confirms direct navigation to `/courses/new` is denied by the React role guard.
3. Teacher registration, administrator approval through the protected Admin API, and teacher login.
4. Teacher course CRUD through the browser: create a course, read its details, update its title and publication status, and delete it.

The test setup creates unique student/teacher email addresses for each run. Teacher approval is performed through the same authenticated Admin API used by the application. An existing Admin account must be provisioned in the development database; this test suite does not create or elevate administrator accounts.

## Prerequisites

- Windows 10/11 with .NET 9 SDK and Visual Studio 2022 or later.
- SQL Server reachable by the API; the Code First database migration has been applied and seeded categories exist.
- Chrome or Edge installed.
- API and built React frontend running together under the `IIS Express` profile at `https://localhost:44350` (default), after running `npm run build:iis`.
- Alternatively, React/Vite may run separately at `http://localhost:5173` by setting `SKILLFORGE_FRONTEND_URL`; the API remains at `https://localhost:44350`.
- A valid active Admin account in the same database.

## Environment variables (PowerShell)

Set these in the current PowerShell session. Never commit real administrator credentials.

```powershell
$env:SKILLFORGE_FRONTEND_URL = "https://localhost:44350" # IIS Express hosted React app
$env:SKILLFORGE_API_URL = "https://localhost:44350"
$env:SKILLFORGE_ADMIN_EMAIL = "<your-active-admin-email>"
$env:SKILLFORGE_ADMIN_PASSWORD = "<your-admin-password>"
$env:SKILLFORGE_BROWSER = "chrome" # or edge
$env:SKILLFORGE_HEADLESS = "false" # set true/omit for headless execution
```

The Admin email/password must belong to an account whose database role is `Admin`. Registration intentionally does not allow public Admin creation.

## Run

Start SQL Server and apply migrations first. Then start the API in Visual Studio using **IIS Express** and start the frontend in another terminal:

```powershell
cd .\skillforge_frontend
Copy-Item .env.development.example .env.development
# Edit .env.development and set VITE_API_PROXY_TARGET=https://localhost:44350
npm ci
npm run dev
```

Run the Selenium suite from a separate terminal:

```powershell
cd .\skillforge_backend
dotnet restore .\SkillForge.sln
dotnet test .\SkillForge.Selenium.Tests\SkillForge.Selenium.Tests.csproj --configuration Release --logger "console;verbosity=normal"
```

Run all backend unit and Selenium tests:

```powershell
dotnet test .\SkillForge.sln --configuration Release
```

## Notes

- Do not run these tests against production data. They create real test users and courses in the configured development database.
- The API helper accepts the local ASP.NET development HTTPS certificate only within the test process. Application TLS validation remains unchanged.
- The suite uses explicit waits and stable form names/accessible labels; it does not use fixed `Thread.Sleep` delays. The browser is configured to trust the local IIS Express development certificate only for this test run.
- If Selenium Manager cannot download a driver, verify browser/network access or install a compatible driver and ensure it is on `PATH`.
