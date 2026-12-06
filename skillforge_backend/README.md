# SkillForge Backend (.NET 9, EF Core Code First)

This package contains the SkillForge ASP.NET Core Web API and its xUnit/Moq test project. It preserves the previous SkillForge domain model (Users, Roles, StudentProfiles, TeacherProfiles, TeacherApprovalHistory, Categories and Courses), but the SQL Server schema is now defined by C# entities and `SkillForgeDbContext` Fluent API configuration.

## Included functionality

- Three roles: Admin, Teacher and Student. Public registration permits Student and Teacher only; The initial Admin is created only through an explicit one-time provisioning command; normal API startup never creates or modifies Admin accounts.
- Student registration and login. Student accounts are active immediately. Students can read published courses and active categories.
- Teacher application registration. Teacher accounts remain pending and cannot authenticate for application access until an Admin approves them.
- Admin can list pending teacher applications and approve/reject them. Each review is stored in `TeacherApprovalHistory`. Rejection disables the teacher account.
- Approved Teachers can create, read, update and delete courses. Course status supports Draft/Published; Students see published courses only.
- JWT authentication, role authorization, password hashing, account/role/approval revalidation on authenticated requests, UTC timestamps, ProblemDetails error responses and SQL Server concurrency tokens.
- Code First role/category seed data, unique indexes, foreign keys, check constraints and rowversion columns.
- xUnit/Moq service and middleware unit tests plus Code First model metadata tests.
- HTTP-level authorization integration tests using `WebApplicationFactory<Program>` and an isolated EF Core InMemory database. These exercise the real JWT bearer authentication and authorization pipeline and assert Student write requests receive HTTP 403 while anonymous write requests receive HTTP 401.

## Database design retained

The existing SkillForge database design was retained at the entity and relationship level. The Code First model includes:

| Table | Purpose |
|---|---|
| Roles | Admin, Teacher, Student lookup |
| Users | Shared identity, password hash, role and account status |
| StudentProfiles | Optional one-to-one student details |
| TeacherProfiles | One-to-one teacher application and approval status |
| TeacherApprovalHistory | Admin decision history for teacher applications |
| Categories | Course categories |
| Courses | Course data, category, creator/updater and publication status |

Important constraints include unique normalized email, unique role name, unique category name, unique course code, unique profile per user, filtered unique employee number, positive credits/duration, valid status values, restrictive foreign-key delete behaviour and SQL Server rowversion concurrency tokens.

**Database safety:** the development connection string targets a fresh `SkillForgeDB` database by default. This avoids accidentally applying an initial Code First migration over the legacy Database First `CourseManagementDB` tables. The logical database design is retained; the old physical database is not dropped or modified. If you specifically need to reuse the existing physical database, stop before `Update-Database` and we will baseline/compare its schema safely first.

## Prerequisites

- Visual Studio 2022 Community with ASP.NET and web development workload
- .NET 9 SDK
- SQL Server instance configured in `SkillForge.Api/appsettings.Development.json`. The supplied development configuration targets `PSILENL151` and database `SkillForgeDB`, matching the instance used in the development screenshots. Change the connection string only if your SQL Server instance name differs.
- Entity Framework Core tools 9.0.23

## 1. Open the solution

Open `SkillForge.sln` in Visual Studio. Restore NuGet packages. The backend project is `SkillForge.Api/SkillForge.Api.csproj`; the tests are in `SkillForge.Api.Tests`.

## 2. Configure secrets

Open Developer PowerShell in the solution directory and run:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "REPLACE-WITH-A-RANDOM-SECRET-OF-AT-LEAST-32-UTF8-BYTES" --project .\SkillForge.Api\SkillForge.Api.csproj
dotnet user-secrets set "AdminProvisioning:Email" "admin@skillforge.edu.com" --project .\SkillForge.Api\SkillForge.Api.csproj
dotnet user-secrets set "AdminProvisioning:Password" "Choose-A-Unique-Strong-Password-2026!" --project .\SkillForge.Api\SkillForge.Api.csproj
dotnet user-secrets set "AdminProvisioning:FullName" "SkillForge System Administrator" --project .\SkillForge.Api\SkillForge.Api.csproj
```

Use your own unique signing key and Admin password. Do not commit these values. `Jwt:SigningKey` must be at least 32 UTF-8 bytes and the provisioning password must contain at least 12 characters. These values are stored outside the repository in .NET User Secrets.

The Admin is **not** created automatically at application startup. If the Admin does not exist, execute the explicit one-time provisioning command in the next section. If the Admin already exists, do not provision again; use the existing-admin password reset operation below if the password is unavailable. Public registration continues to allow Student and Teacher only.

## 3. Configure SQL Server

The supplied `appsettings.Development.json` is configured for the SQL Server instance used by this project:

```text
Server=PSILENL151;Database=SkillForgeDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

This uses Windows Integrated Authentication. If your SQL Server instance name differs, edit `appsettings.Development.json` or set `ConnectionStrings__DefaultConnection`. Do not put production credentials in appsettings files.

## 4. Apply the included Code First migration

The initial migration and model snapshot are already included under `SkillForge.Api/Data/Migrations`. **Do not generate another `InitialCreate` migration.** From the solution root, install/update the EF tool only if needed:

```powershell
dotnet tool install --global dotnet-ef --version 9.0.23
```

If it is already installed, update it instead:

```powershell
dotnet tool update --global dotnet-ef --version 9.0.23
```

Apply the existing migration from the solution root:

```powershell
dotnet ef database update --project .\SkillForge.Api\SkillForge.Api.csproj --startup-project .\SkillForge.Api\SkillForge.Api.csproj --context SkillForgeDbContext
```

Alternatively, in Visual Studio Package Manager Console, set Default project to `SkillForge.Api` and run:

```powershell
Update-Database -Context SkillForgeDbContext
```

The design-time factory creates the DbContext directly for EF tooling and does not execute application startup or Admin operations. The migration seeds the three roles and six course categories. If `SkillForgeDB` already contains the `20261204092416_InitialCreate` row in `dbo.__EFMigrationsHistory`, EF has already applied this migration; do not delete the history row or rerun a destructive reset. Never run the legacy destructive SQL reset script against a database containing data.

## 5. Provision the initial Admin (one-time operation)

Run this from the solution root after the database migration has been applied and the User Secrets above have been configured:

```powershell
dotnet run --project .\SkillForge.Api\SkillForge.Api.csproj --launch-profile SkillForge.Api -- --provision-admin
```

The application builds its normal dependency-injection container, invokes `AdminProvisioner`, creates one active Admin account with an ASP.NET Core `PasswordHasher` hash, prints a confirmation and exits without starting the HTTP server. If an Admin already exists, the command refuses to create or modify another account. It also refuses an email already assigned to another user. The command is deliberately separate from normal API startup.

After successful provisioning, remove the provisioning password from User Secrets while retaining the JWT signing key:

```powershell
dotnet user-secrets remove "AdminProvisioning:Password" --project .\SkillForge.Api\SkillForge.Api.csproj
```

Keep the Admin email/full name settings only if you need them for future operational reference; they are not required for normal startup.

### Reset the password of an existing Admin

If the Admin already exists but its original password is unavailable, do **not** run `--provision-admin` again. Set a temporary reset password:

```powershell
dotnet user-secrets set "AdminProvisioning:ResetPassword" "Choose-A-New-Unique-Password-2026!" --project .\SkillForge.Api\SkillForge.Api.csproj
```

Then run this explicit local console command from the solution root:

```powershell
dotnet run --project .\SkillForge.Api\SkillForge.Api.csproj --launch-profile SkillForge.Api -- --reset-admin-password
```

The command only updates the password hash of the existing Active Admin identified by `AdminProvisioning:Email`. It refuses to create an account, reset a non-Admin account, or reset an inactive account. It is not an HTTP endpoint and does not run during normal startup. After success, remove the temporary secret:

```powershell
dotnet user-secrets remove "AdminProvisioning:ResetPassword" --project .\SkillForge.Api\SkillForge.Api.csproj
```

## 6. Build and test

From the solution root:

```powershell
dotnet restore .\SkillForge.sln
dotnet build .\SkillForge.sln --configuration Debug
dotnet test .\SkillForge.Api.Tests\SkillForge.Api.Tests.csproj --configuration Debug --logger "console;verbosity=normal"
```

The test project mocks repository interfaces for service tests, and uses EF Core InMemory for Admin provisioning and model tests, so the unit tests do not require a live SQL Server.

## HTTP-level role authorization integration tests

`SkillForge.Api.Tests/Integration/CourseRoleAuthorizationTests.cs` sends real HTTP requests through the ASP.NET Core test server. The test host uses the production `Program` startup, JWT bearer authentication, authorization middleware, controller route attributes and `CoursesController`; only SQL Server is replaced with an isolated EF Core InMemory database.

Coverage:
- Authenticated Student `POST /api/courses` returns **403 Forbidden**.
- Authenticated Student `PUT /api/courses/{id}` returns **403 Forbidden**.
- Authenticated Student `DELETE /api/courses/{id}` returns **403 Forbidden**.
- Anonymous requests to those three write endpoints return **401 Unauthorized**.

Run these together with the other backend tests:

```powershell
dotnet test .\SkillForge.Api.Tests\SkillForge.Api.Tests.csproj --configuration Release --logger "console;verbosity=normal"
```

The HTTP tests use a signed test JWT and a seeded active Student identity. They do not connect to the development SQL Server and do not use real user credentials.

## Selenium browser tests

The separate `SkillForge.Selenium.Tests` project covers the assignment E2E scenarios. For the assignment deployment path, build the React app with `npm run build:iis` so IIS Express serves both the frontend and API from `https://localhost:44350/`. Follow the Selenium project README to configure the active Admin test account. For hot-reload development, you may run Vite separately. Run the E2E suite with:

```powershell
dotnet test .\SkillForge.Selenium.Tests\SkillForge.Selenium.Tests.csproj --configuration Release --logger "console;verbosity=normal"
```

To run both backend unit tests and Selenium tests after the API/frontend/database are running, use `dotnet test .\SkillForge.sln --configuration Release`.

## 7. Run the API

In Visual Studio, set `SkillForge.Api` as startup project and choose `IIS Express` for the assignment deployment. After `npm run build:iis`, IIS Express serves the React frontend at `https://localhost:44350/`, with Swagger at `https://localhost:44350/swagger`. You may also choose the `SkillForge.Api` Kestrel profile for API-only development. Alternatively:

```powershell
cd .\SkillForge.Api
dotnet run --launch-profile SkillForge.Api
```

The direct Kestrel profile listens at `http://localhost:5000`. The IIS Express profile exposes the configured SSL port `44350` (Swagger at `https://localhost:44350/swagger/index.html`). Normal API startup does not create or reset Admin accounts. Apply migrations and ensure an Active Admin exists before testing Admin endpoints.

Health endpoint:

```text
GET http://localhost:5000/api/health
```

Swagger UI in Development:

```text
http://localhost:5000/swagger/index.html
```

For the supplied IIS Express profile, use `https://localhost:44350/swagger/index.html`. The API uses Swashbuckle Swagger; it does not use the separate built-in Microsoft OpenAPI middleware. Use `SkillForge.Api.http` or Postman for request testing.

## API contract

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Anonymous | Register Student or submit Teacher application |
| POST | `/api/auth/login` | Anonymous | Authenticate and return JWT |
| GET | `/api/auth/me` | Authenticated | Current account details |
| GET | `/api/health` | Anonymous | API and SQL connection health |
| GET | `/api/categories` | Student, Teacher | List active categories |
| GET | `/api/categories/{id}` | Student, Teacher | Category details |
| GET | `/api/courses` | Student, Teacher | Paged course list; Students see Published only |
| GET | `/api/courses/{id}` | Student, Teacher | Course details with visibility rules |
| POST | `/api/courses` | Approved Teacher | Create Draft course |
| PUT | `/api/courses/{id}` | Approved Teacher | Update course and optional publication status |
| DELETE | `/api/courses/{id}` | Approved Teacher | Delete course |
| GET | `/api/admin/teachers/pending` | Admin | List pending teacher applications |
| PUT | `/api/admin/teachers/{id}/approve` | Admin | Approve teacher and activate account |
| PUT | `/api/admin/teachers/{id}/reject` | Admin | Reject teacher and disable account |

## Registration rules carried forward

The previous SkillForge project applied managed email conventions. This implementation retains them: Student email format `name.student@skillforge.edu.com`; Teacher email format `name.teacher@skillforge.edu.com`. Teacher applications additionally require Department, HighestQualification, Specialization and YearsOfExperience. Student profile fields are optional as a group; if supplied, the required profile fields must be complete. These are existing SkillForge domain rules, not general email requirements from the new assignment.

## Authorization behaviour

- Unauthenticated requests to protected routes return 401.
- Authenticated users without the required role receive 403.
- Student write attempts to course routes receive 403.
- Pending/rejected/deactivated Teachers cannot access protected APIs.
- The API rechecks account status, role and Teacher approval against SQL Server when validating each JWT.
- Admin cannot be self-registered. The first Admin is provisioned only through the explicit `--provision-admin` operational command; public registration cannot assign the Admin role.

## Important implementation notes

- The initial migration is included in `SkillForge.Api/Data/Migrations`; apply it with `dotnet ef database update` rather than generating a duplicate migration.
- This package was statically audited, but the current editing environment does not have the .NET SDK. Run restore, build and tests on the Windows development machine before treating the package as runtime-verified.
- The frontend has intentionally not been modified or packaged in this backend-only phase.

## Production configuration and security

For a production deployment, configure these values through the host's environment variables or a secret manager (never commit them):

```text
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=<production SQL Server connection string>
Jwt__SigningKey=<random secret with at least 32 UTF-8 bytes>
Jwt__Issuer=<stable issuer>
Jwt__Audience=<stable audience>
Cors__AllowedOrigins__0=https://<your-frontend-host>
ForwardedHeaders__KnownProxies__0=<trusted reverse-proxy IP, when applicable>
```

The API refuses to start outside Development if no valid `Cors:AllowedOrigins` value is configured. Forwarded IP/protocol headers are trusted only from explicitly configured known proxies. Auth endpoints have a fixed-window limit of 20 requests per minute per client IP; configure forwarded-header trust correctly when deployed behind a reverse proxy.

### Course ownership rule

Teacher authorization is enforced twice: the controller requires the Teacher role, and `CourseService` verifies that `CreatedByUserId` matches the authenticated teacher for update and delete. A teacher receives HTTP 403 when attempting to modify another teacher's course. `CourseResponseDto` exposes `CreatedByUserId` so the frontend can hide management actions for courses it does not own. This property reuses an existing entity column and does not require a database migration.

### Runtime lifecycle

This project currently targets `net9.0` to preserve the tested assignment environment. .NET 9 reached end of support on 10 November 2026. Before a real production release, retarget to .NET 10 LTS, update the ASP.NET Core and EF Core package versions together, install the supported SDK/runtime and rerun the complete build/test suite. See the root `PRODUCTION_READINESS.md`.

### Validation after this package's hardening changes

The latest pre-hardening local Postman run was 31/31 passing and the prior backend suite was 44/44 passing. This consolidated package adds two course ownership service tests and auth endpoint rate limiting. Run the following before using this revised backend:

```powershell
dotnet restore .\SkillForge.Api\SkillForge.Api.csproj
dotnet build .\SkillForge.Api\SkillForge.Api.csproj
dotnet test .\SkillForge.Api.Tests\SkillForge.Api.Tests.csproj
```

### Login troubleshooting

`POST /api/auth/login` returns HTTP 401 with the same generic message when the email is not found or the password hash does not validate. This is expected authentication behaviour; Visual Studio may pause on the thrown `ApiException` when the debugger is configured to break on user-unhandled exceptions, even though `ApiExceptionMiddleware` converts it into an HTTP response. Do not change the authentication code to suppress this security response. If the existing Admin password is no longer known, use the documented explicit `--reset-admin-password` operation for the already-existing Active Admin account; do not run `--provision-admin`.
