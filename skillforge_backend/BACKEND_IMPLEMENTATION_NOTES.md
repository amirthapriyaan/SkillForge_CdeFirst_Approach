# Backend implementation notes

## Source reuse and changes

- Retained the existing SkillForge business domain: three roles, teacher application approval/rejection, approval history, student/teacher profiles, categories, course CRUD, draft/published visibility, JWT and PasswordHasher.
- Renamed the backend project/assembly and namespaces to `SkillForge.Api`.
- Replaced the Database First-scaffolded DbContext configuration with an explicitly Code First `SkillForgeDbContext` using Fluent API.
- Added deterministic Code First seed data for Admin/Teacher/Student roles and six categories.
- Added database check constraints for status values, positive course credits/duration and student year bounds.
- Added an EF design-time factory so migrations can be created without running application startup or Admin provisioning.
- Kept rowversion concurrency, unique indexes, restrictive foreign keys and filtered unique employee number.
- Preserved service tests and added model metadata and teacher rejection/review-note tests.
- Removed generated `bin`, `obj`, `.vs`, user-specific files and the machine-specific SQL Server connection string.

## Verification boundary

The package was source-inspected and structurally checked. The environment does not have the .NET SDK (`dotnet` command unavailable), so compilation, migration generation, SQL Server startup and xUnit execution could not be run here. Run the README commands on Windows and share the first build/test output for the next verification checkpoint.


## Admin provisioning update

Replaced startup-time `AdminSeeder` with explicit `AdminProvisioner`. Normal API startup no longer requires an Admin password and never creates or modifies an Admin account. After applying migrations, run `dotnet run --project .\SkillForge.Api\SkillForge.Api.csproj --launch-profile SkillForge.Api -- --provision-admin`. The command validates the configured email and a minimum 12-character password, refuses to create a second Admin or reuse another account's email, hashes the password with ASP.NET Core `PasswordHasher`, saves the active Admin, and exits. Added xUnit tests for successful provisioning, password hashing, duplicate provisioning, invalid email and weak password.
