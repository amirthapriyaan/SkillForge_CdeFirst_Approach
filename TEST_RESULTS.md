# Consolidated Package Verification Log

## Frontend — verified in the available test runtime

Command executed:

```bash
node node_modules/jest/bin/jest.js --runInBand --coverage --silent
```

Result:

- Test suites: **15 passed / 15 total**
- Tests: **90 passed / 90 total**
- Statements: **80.34%**
- Branches: **70.62%**
- Functions: **74.54%**
- Lines: **84.64%**
- Jest coverage thresholds: passed

All 42 JavaScript/JSX files were parsed successfully, all relative imports resolved, and all 6 CSS files parsed successfully.

The build container is Linux, but the dependency tree available from the prior Windows project did not contain Rollup's Linux optional native package. The package registry was unavailable to install it. Therefore `vite build` could not be verified in this container. On Windows, run `npm ci` to install platform-correct optional dependencies, then run `npm run build`.

## Backend — pending local verification after security changes

The user previously reported **44/44 backend tests passing** and **31/31 Postman assertions passing** against the pre-hardening backend. This package adds:

1. Course creator ownership checks for update and delete.
2. Two xUnit service tests for cross-teacher update/delete rejection.
3. `CreatedByUserId` in the course response DTO for role-aware UI actions.
4. A 20-per-minute fixed-window rate limit on authentication endpoints.
5. Explicit trusted-proxy configuration for forwarded headers.

The current execution environment does not have the .NET SDK, so the updated backend was not built or tested here. Run the commands in the root README on Windows. Expected xUnit total should be 46 if the previous 44-test baseline remains unchanged.

## Live integration — not yet re-run against this revised package

The 31/31 Postman run occurred before the new backend ownership and rate-limit changes. Re-run the Postman collection against this consolidated package. Add/verify a cross-teacher update and delete attempt; both should return 403, while the course creator should retain management access.


## Selenium / browser end-to-end tests — added, execution pending

A separate `SkillForge.Selenium.Tests` C# xUnit project has now been added to `SkillForge.sln`. It contains four browser scenarios: Student registration/login/session restoration/logout, Student read-only access with create/edit/delete controls hidden and direct teacher-route denial, Teacher registration/Admin approval/login, and Teacher course create/read/update/delete through the UI. Selenium Manager is used for Chrome/Edge driver discovery, and tests use explicit waits.

**These new Selenium tests have not been executed in this environment.** The current runtime has no .NET SDK, SQL Server, IIS Express, browser session or configured Admin credentials. Run the documented PowerShell setup on the Windows development machine and record the actual result before submission. Do not represent the Selenium suite as passing until that run succeeds.


## HTTP authorization integration tests added (2026-12-05)

Added `Microsoft.AspNetCore.Mvc.Testing` and `SkillForge.Api.Tests/Integration/CourseRoleAuthorizationTests.cs`. These tests host the real API using `WebApplicationFactory<Program>`, preserve the real JWT bearer authentication and authorization pipeline, and replace the SQL Server provider with an isolated EF Core InMemory database.

The tests assert that an authenticated Student receives HTTP 403 for `POST /api/courses`, `PUT /api/courses/{id}`, and `DELETE /api/courses/{id}`. They also assert that anonymous requests to the same write endpoints receive HTTP 401. This closes the prior evidence gap where service-level role/ownership tests did not demonstrate controller/HTTP role enforcement.

**Execution status:** Added to source; not executed in this environment because the .NET SDK is unavailable. Run `dotnet test .\SkillForge.Api.Tests\SkillForge.Api.Tests.csproj --configuration Release` on the Windows development machine and record the actual result before submission.


## UI reference alignment and IIS Express full-app hosting update (2026-12-06)

The ADO.NET project uploaded on 2026-12-06 was inspected as a visual reference only. Its forest-green/emerald brand palette, SkillForge logo, sidebar identity, top navigation and role chip styling were carried into the Code First React UI. The existing React routes (login, registration, dashboard, course catalogue, course details, course create/edit, profile, unauthorized/not-found and Admin teacher approvals) remain React pages and retain the Code First API contracts. AngularJS, ADO.NET and Jasmine/Karma were not introduced into this Code First project.

The API host now serves the React production bundle from `SkillForge.Api/wwwroot` and provides a client-side route fallback. `npm run build:iis` builds the React bundle into that folder. The IIS Express profile opens the site root, so the full application can be demonstrated at `https://localhost:44350/`, with Swagger at `/swagger`. The generated `wwwroot` bundle is ignored by Git and should be recreated from source with `npm run build:iis`.

**Verification status of this update:** source/configuration changes were statically inspected, `package.json` JSON parsed, and `vite.config.js` passed `node --check`. The package install attempt timed out in this environment; Jest, Vite production build, .NET build/tests and IIS Express runtime were not executable here. The updated project must complete the Windows verification checklist before being described as fully submission-ready.

## Review fixes (2026-12-06)

- Frontend re-verified: `npx jest --runInBand --coverage --ci` → **16 suites, 96/96 tests pass**; `vite build` succeeds. New `http.test.js` covers the Axios Bearer-header and 401 session-expiry interceptors (`http.js` coverage 0% → 92%).
- Added backend HTTP authorization tests proving an approved Teacher is **not** rejected on write endpoints (`ApprovedTeacher_WriteCourseEndpoints_PassAuthorization`, `ApprovedTeacher_DeleteMissingCourse_Returns404`) and a seeded Teacher in `SkillForgeApiFactory`. Expected xUnit total is now 46 + 4 new cases (1 Fact + 3 Theory rows) — **not executed here (no .NET SDK / NuGet); run `dotnet test` on Windows.**
- `appsettings.Development.json` now uses LocalDB instead of a machine name and contains a clearly marked DEV-ONLY JWT key so the API starts without user-secrets. User Secrets still override it; Production has no key and must supply one.
- Student/Teacher email convention corrected from `@skillforage.edu.com` to `@skillforge.edu.com` across backend, frontend, tests and docs. Accounts already registered with the old spelling can still sign in (only registration validation changed), but new registrations must use the new spelling.
