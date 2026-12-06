# Code First Assignment — Conceptual Topics and Project Mapping

This note covers the conceptual topics listed in Section 8 of the assignment and connects them to the SkillForge implementation. It supplements the source code; it does not replace the implementation or test evidence.

## 8.1 Model–View–Controller (MVC) and Web API

- **Model:** represents the application's data and rules. In SkillForge, entity classes such as `User`, `Role`, `Course`, `Category`, `StudentProfile` and `TeacherProfile` represent persisted data.
- **Controller:** receives HTTP requests, validates request models and delegates work to services. Examples include `AuthController`, `CoursesController`, `CategoriesController` and `AdminController`.
- **View:** in a traditional MVC application, renders the user interface. This assignment uses a separate React frontend rather than Razor views.
- **Web API pattern:** controllers expose HTTP endpoints that exchange JSON. React calls these endpoints through Axios. JWT bearer tokens are sent in the `Authorization` header for protected requests.

The application is layered so controllers do not contain database query logic: Controller → Service → Repository → EF Core DbContext → SQL Server.

## 8.2 SQL Server Management Studio (SSMS)

SSMS is used to connect to the configured SQL Server instance, inspect the `SkillForgeDB` database, view tables and constraints, run SQL queries, and verify that EF Core migrations created the expected schema and seed rows.

Before applying a migration, verify the connection string in `skillforge_backend/SkillForge.Api/appsettings.Development.json` so the migration targets the intended local database.

## 8.3 Database Design Concepts

### Entity–Relationship (ER) model

The main relationships configured in `SkillForgeDbContext.OnModelCreating` are:

```mermaid
erDiagram
    Role ||--o{ User : assigns
    User ||--o| StudentProfile : has
    User ||--o| TeacherProfile : has
    User ||--o{ TeacherApprovalHistory : subject
    User ||--o{ TeacherApprovalHistory : reviews
    Category ||--o{ Course : groups
    User ||--o{ Course : creates
    User ||--o{ Course : updates
```

The one-to-one profile relationships keep role-specific data separate from common account data. Course records reference a category and the teacher who created/updated them.

### Normalization

The schema separates concepts that have different responsibilities:

- `Roles` stores role definitions once; `Users` references a role by `RoleId`.
- `Users` stores common account information; student and teacher profile tables store role-specific attributes.
- `Categories` stores category names once; `Courses` references a category by `CategoryId`.
- `TeacherApprovalHistory` stores each review event separately rather than overwriting the complete approval history on the user record.

This reduces repeated descriptive data and supports referential integrity. Unique indexes prevent duplicate emails, role names, category names, course codes and one-to-one profile ownership.

### Tables

Tables store entities as rows and attributes as columns. Primary keys identify rows; foreign keys preserve relationships. SkillForge additionally uses check constraints, indexes, defaults and SQL Server `rowversion` concurrency tokens where configured.

### Joins and subqueries

A join combines related rows. Example: list courses with their category and creator:

```sql
SELECT c.CourseCode, c.Title, cat.CategoryName, u.FullName AS CreatedBy
FROM dbo.Courses AS c
INNER JOIN dbo.Categories AS cat ON cat.CategoryId = c.CategoryId
INNER JOIN dbo.Users AS u ON u.UserId = c.CreatedByUserId;
```

A subquery can filter users based on related data. Example: find approved teachers:

```sql
SELECT u.UserId, u.FullName, u.Email
FROM dbo.Users AS u
WHERE u.RoleId = (SELECT r.RoleId FROM dbo.Roles AS r WHERE r.RoleName = 'Teacher')
  AND EXISTS (
      SELECT 1
      FROM dbo.TeacherProfiles AS tp
      WHERE tp.UserId = u.UserId
        AND tp.ApprovalStatus = 'Approved'
  );
```

These queries are illustrative SSMS learning examples; the application performs its normal data access through EF Core repositories.

## 8.4 Entity Framework Core Code First

- **Model classes:** C# entity classes define the application's data structure.
- **DbContext:** `SkillForgeDbContext` exposes entity sets and configures how EF Core maps them to SQL Server.
- **Migrations:** versioned schema changes are stored in `SkillForge.Api/Data/Migrations`. They allow the database schema to evolve alongside the C# models.
- **Data Annotations:** attributes such as `[Required]`, `[StringLength]` and `[Range]` express validation and mapping rules on request/entity models where appropriate.
- **Fluent API:** `OnModelCreating` configures table names, primary/foreign keys, relationship cardinality, delete behavior, indexes, unique constraints, check constraints, defaults, concurrency tokens and seed data.
- **Seed data:** roles and course categories are inserted through `HasData` and recorded in the initial migration.

### Common migration commands

Package Manager Console (Visual Studio):

```powershell
Add-Migration InitialCreate
Update-Database
Remove-Migration
```

Equivalent .NET CLI commands (run from the backend solution directory):

```powershell
dotnet ef migrations add InitialCreate --project .\SkillForge.Api\SkillForge.Api.csproj --startup-project .\SkillForge.Api\SkillForge.Api.csproj
dotnet ef database update --project .\SkillForge.Api\SkillForge.Api.csproj --startup-project .\SkillForge.Api\SkillForge.Api.csproj
dotnet ef migrations remove --project .\SkillForge.Api\SkillForge.Api.csproj --startup-project .\SkillForge.Api\SkillForge.Api.csproj
```

Use `Remove-Migration` / `dotnet ef migrations remove` only for the latest migration that has not been applied to a database, or after deliberately rolling back the database as appropriate. Do not run destructive migration commands against a database without checking its target and backup.

## 8.5 Visual Studio and Entity Framework

Visual Studio Community is the IDE used to open `SkillForge.sln`, edit C# projects, manage NuGet packages, run the API with IIS Express, inspect build errors and execute tests. EF Core tooling is used to create/apply migrations; SQL Server remains the database engine.

## 8.6 Unit Testing and Regression Testing

Unit tests isolate service behavior. The backend uses xUnit and Moq to test services and repository interactions using Arrange–Act–Assert:

1. **Arrange:** create test entities, mock repository responses and prepare the service.
2. **Act:** call the method under test.
3. **Assert:** verify the result, exception or expected repository interaction.

The React frontend uses Jest and React Testing Library to render components, simulate user actions and mock Axios/API modules. Regression testing means rerunning these suites after code changes so previously working behavior remains correct.

## 8.7 Selenium Testing

Selenium WebDriver automates a real browser. The separate `SkillForge.Selenium.Tests` C# xUnit project exercises user workflows through the React UI: registration, login/session restoration, Student read-only controls, Teacher course CRUD and logout. The tests use explicit waits rather than fixed sleeps. They should be run after unit tests and with the local SQL Server, IIS Express-hosted app, browser and test Admin account configured.

## 8.8 OOP with MVC Architecture

The project uses object-oriented principles:

- **Encapsulation:** entity and service classes group state and behavior behind clear interfaces.
- **Abstraction:** repository and service interfaces hide persistence details from controllers.
- **Separation of concerns:** controllers handle HTTP, services implement business rules, repositories access data, and React components render the UI.
- **Dependency injection:** ASP.NET Core supplies repository and service implementations to consumers.
- **Single responsibility:** each controller/service/repository has a focused role.

This keeps the Web API modular and easier to test and maintain.
