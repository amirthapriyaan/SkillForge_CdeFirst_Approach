# SkillForge — Code First Full-Stack Application

This folder contains the consolidated SkillForge solution in the requested layout:

```text
skill_forge_CodeFirstApproach/
├── skillforge_backend/       # ASP.NET Core Web API, .NET 9, EF Core Code First, SQL Server, xUnit
├── skillforge_frontend/      # React 18, Vite, JavaScript, Axios, Jest, React Testing Library
├── REUSE_AND_POLISH_REPORT.md
└── PRODUCTION_READINESS.md
```

## What was reused from the earlier SkillForge assignment

The previous Database First frontend supplied useful patterns: React + Vite, Axios API modules, an authentication context, JWT request headers, protected routes, role-based navigation, course listing/forms, teacher review workflow and Jest/React Testing Library. These concepts were retained, not blindly copied. The previous database-first backend was not substituted for this Code First backend; the current Code First API, migrations, entities and tests remain authoritative.

The new frontend has been reorganized and redesigned around the current API DTOs. See `REUSE_AND_POLISH_REPORT.md` for the detailed audit and changes. See `SUBMISSION_REQUIREMENTS_CHECKLIST.md` for a requirement-by-requirement traceability matrix and the final verification steps. See `ASSIGNMENT_CONCEPTS.md` for the Section 8 conceptual topics, ER model, SQL examples and migration command reference.

## Prerequisites

- Visual Studio with the .NET SDK required by the backend project (currently `net9.0` for assignment compatibility).
- SQL Server and SSMS.
- Node.js 20 LTS or later and npm 10+.
- Postman for API regression testing.

> **Production lifecycle warning:** .NET 9 reached end of support on 10 November 2026. The project remains on .NET 9 to preserve the currently tested assignment environment. Before a real production deployment, retarget to .NET 10 LTS, update EF Core/provider packages together, and rerun all backend tests. Microsoft lists .NET 10 LTS support through November 2028. See the Microsoft support references in `PRODUCTION_READINESS.md`.

## 1. Database and backend setup

Open Developer PowerShell in this folder:

```powershell
cd .\skillforge_backend
```

Configure local secrets using the API project path (do not put these in appsettings or Git):

```powershell
dotnet user-secrets set "Jwt:SigningKey" "REPLACE-WITH-A-RANDOM-SECRET-AT-LEAST-32-BYTES" --project .\SkillForge.Api\SkillForge.Api.csproj
```

The Development and fallback connection strings are configured for the existing `PSILENL151` SQL Server instance and `SkillForgeDB` database using Windows Integrated Authentication. If your SQL Server instance name differs on another machine, update `ConnectionStrings:DefaultConnection` in `SkillForge.Api\appsettings.Development.json`. Review the target before applying migrations. Apply migrations only after confirming the target database:

```powershell
dotnet ef database update --project .\SkillForge.Api\SkillForge.Api.csproj --startup-project .\SkillForge.Api\SkillForge.Api.csproj
```

The database already provisioned for the current local run contains the existing Admin account. Do not run `--provision-admin` again. To reset that existing account, use the explicit `AdminProvisioning:ResetPassword` User Secret and `--reset-admin-password` command documented in the backend README.

Build and test the backend:

```powershell
dotnet restore .\SkillForge.Api\SkillForge.Api.csproj
dotnet build .\SkillForge.sln --configuration Release
dotnet test .\SkillForge.Api.Tests\SkillForge.Api.Tests.csproj --configuration Release
```

Run the API:

```powershell
dotnet run --project .\SkillForge.Api\SkillForge.Api.csproj --launch-profile SkillForge.Api
```

The current launch profile uses `http://localhost:5000`; confirm the actual `Now listening on` address in the terminal. Swagger is available at `/swagger` in Development.

## 2. Frontend setup

Install dependencies, run Jest tests and build the React frontend:

```powershell
cd .\\skillforge_frontend
npm ci
npm test
npm run build
```

### Full application hosted by IIS Express

For the assignment's IIS Express deployment, build React directly into the API's `wwwroot` folder:

```powershell
npm run build:iis
```

Then open `SkillForge.sln` in Visual Studio, select **IIS Express** as the startup profile and press **F5**.

- React application: `https://localhost:44350/`
- Swagger: `https://localhost:44350/swagger`
- API: `https://localhost:44350/api/...`

ASP.NET Core serves the static React files and routes client-side URLs back to `index.html`. Unknown `/api` and `/swagger` routes remain 404 responses. Re-run `npm run build:iis` after frontend changes. The generated `SkillForge.Api/wwwroot` bundle is ignored by Git and can be regenerated from the React source.

### Optional Vite hot-reload development

For frontend development, keep IIS Express running and use a second terminal:

```powershell
Copy-Item .env.development.example .env.development
# Confirm VITE_API_PROXY_TARGET=https://localhost:44350
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api` to IIS Express. This is a development convenience; use the IIS Express hosted bundle for the assignment deployment demonstration.

## 3. Selenium end-to-end verification

After the SQL Server database is migrated, the Admin account is provisioned, the React app is built with `npm run build:iis`, and IIS Express is running, set the Admin credentials in the current PowerShell session:

```powershell
$env:SKILLFORGE_FRONTEND_URL = "https://localhost:44350"
$env:SKILLFORGE_API_URL = "https://localhost:44350"
$env:SKILLFORGE_ADMIN_EMAIL = "your-active-admin-email"
$env:SKILLFORGE_ADMIN_PASSWORD = "your-admin-password"
$env:SKILLFORGE_BROWSER = "chrome" # or edge
$env:SKILLFORGE_HEADLESS = "false"
```

Run the Selenium project:

```powershell
cd .\\skillforge_backend
dotnet test .\\SkillForge.Selenium.Tests\\SkillForge.Selenium.Tests.csproj --configuration Release --logger "console;verbosity=normal"
```

The Selenium suite creates unique test accounts and courses in the configured development database. Do not run it against production data.

## 4. User roles and workflows

- **Admin:** dashboard, pending teacher queue, approve/reject teacher applications, account/profile view.
- **Teacher:** dashboard, course library, create/update/publish/draft/delete own courses, account/profile view.
- **Student:** dashboard, published course catalogue, search, category filtering, pagination, course details and account/profile view.

The frontend hides course management actions for courses owned by another teacher. The backend now independently enforces ownership on update and delete; frontend visibility is not treated as a security boundary.

## 5. Frontend test suite

Jest + React Testing Library currently contains 90 tests across 15 suites. The verified local test run passed all 90 tests. The test command also collects coverage; the observed coverage was 80.34% statements, 70.62% branches, 74.54% functions and 84.64% lines. Tests cover API client contracts, authentication/session handling, friendly errors, role-aware cards, dashboard views, course catalogue, course create/edit, course details, Admin teacher review, profile/layout, feedback components and confirmation dialogs.

These are unit/component tests with mocked API modules. They do not replace browser E2E tests against SQL Server.

## 6. Current integration state

The previous API/Postman run completed 31/31 assertions against the live API. The backend changes in this package add course ownership enforcement and authentication endpoint rate limiting, so rerun backend tests and the Postman suite after opening this consolidated copy. Do not assume the old 31-request run validated these newly added security changes.

## Important security notes

- Never commit User Secrets, production signing keys, database passwords, or `.env` files.
- Production must use HTTPS, a supported .NET runtime, managed secrets, a production SQL Server account with least privilege, database backups, monitoring and a trusted frontend CORS origin.
- The API uses bearer JWTs; the frontend stores the access token in `sessionStorage` because the current API does not expose an HttpOnly cookie or refresh-token endpoint. This reduces long-lived persistence but does not eliminate XSS risk. A secure HttpOnly cookie/BFF architecture is a future security improvement.
- Profile editing is intentionally not shown because the current API does not expose a profile-update endpoint.
