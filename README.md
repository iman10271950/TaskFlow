# TaskFlow API

A task-management REST API with **JWT authentication, refresh-token rotation and role-based access**, built with **ASP.NET Core 8**, **EF Core** and **SQL Server** using **Clean Architecture**.

## Features
- Register / login / refresh / logout
- Short-lived JWT access tokens (15 min) and rotating refresh tokens (7 days)
- Tasks CRUD with ownership rules: users see only their own tasks, admins see all
- Filtering by status and pagination (`page`, `pageSize`, newest first)
- Consistent error responses (`ProblemDetails`): 400, 401, 404, 409
- Swagger UI with a Bearer "Authorize" button, Docker support, unit tests, GitHub Actions CI

## Security design
- **Passwords** are hashed with PBKDF2-SHA256 (100,000 iterations, random 16-byte salt) and compared in constant time. Plain passwords are never stored or logged.
- **Refresh tokens** are random 64-byte values. Only a SHA-256 hash is stored, so a database leak does not expose usable tokens.
- **Rotation**: each refresh revokes the presented token and issues a new pair. Reusing an old token fails with 401.
- **No information leak**: another user's task returns 404, not 403, so its existence is not revealed.
- The JWT signing secret must be supplied through configuration (`Jwt__Secret`, at least 32 characters). The app refuses to start without it.

## Architecture
```
src/
  TaskFlow.Domain          Entities and business rules (no dependencies)
  TaskFlow.Application     Use cases (AuthService, TaskService), DTOs, interfaces
  TaskFlow.Infrastructure  EF Core, repositories, PBKDF2 hasher, JWT service
  TaskFlow.Api             Controllers, JWT setup, error middleware
tests/
  TaskFlow.Tests           xUnit tests for services, hashing and tokens
```
Dependencies point inward: Api -> Infrastructure -> Application -> Domain.

## Run with Docker
```bash
docker compose up --build
```
Open http://localhost:8080/swagger. A demo admin (`admin@example.com` / `Admin_demo_pass_123`) is seeded from `docker-compose.yml`. These are demo values only.

## Run locally
Requires the .NET 8 SDK and SQL Server. Set the secret first (PowerShell):
```powershell
$env:Jwt__Secret = "a-long-random-secret-with-at-least-32-chars"
dotnet run --project src/TaskFlow.Api
dotnet test
```

## Endpoints
| Method | Route | Auth | Description |
|---|---|---|---|
| POST | /api/auth/register | no | Create account, returns tokens |
| POST | /api/auth/login | no | Returns access + refresh token |
| POST | /api/auth/refresh | no | Rotate refresh token |
| POST | /api/auth/logout | no | Revoke a refresh token |
| POST | /api/tasks | yes | Create task |
| GET | /api/tasks?status=&page=&pageSize= | yes | List tasks (paged) |
| GET/PUT/DELETE | /api/tasks/{id} | yes | Read, update, delete |

## Known limitations / next steps
- Refresh-token reuse does not revoke the whole token family yet.
- No rate limiting or account lockout on login.
- Schema is created with `EnsureCreated`; use EF Core migrations for real deployments.
- No email verification or password reset.
- No integration tests against a real SQL Server (Testcontainers would be the next step).
