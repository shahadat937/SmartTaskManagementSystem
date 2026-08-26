# Smart Task Management System

A full-stack task/project management application built with **ASP.NET Core 9 (Clean Architecture)** and **Angular 18 (standalone components)**, featuring JWT auth with refresh tokens, role-based authorization, and an AI-powered task description improver.

## Project Overview

Users register/log in, get assigned one of three roles (Admin, Project Manager, Team Member), and manage Projects and Tasks within their permission scope. A dashboard surfaces key stats, and an AI endpoint rewrites rough task descriptions into clear, professional, actionable text.

## Technology Stack

**Backend:** ASP.NET Core 9, EF Core 9 (SQL Server), JWT Bearer auth, FluentValidation, AutoMapper, Serilog, Swashbuckle, AspNetCoreRateLimit.
**Frontend:** Angular 18 (standalone components, no NgModules), TypeScript, Reactive Forms, functional route guards & HTTP interceptors.
**AI:** OpenAI Chat Completions API (`gpt-4o-mini` by default) for the task-description-improvement feature.

## Architecture

Clean Architecture, four projects:

```
backend/
  src/
    Domain/          entities, enums, repository interface — no external dependencies
    Application/     DTOs, service interfaces + implementations, FluentValidation validators, AutoMapper profiles
    Infrastructure/  EF Core DbContext & configurations, JWT/password services, OpenAI client, DI wiring
    API/             controllers, middleware, Program.cs (composition root)
```

Dependency direction: `API -> Infrastructure -> Application -> Domain`. Domain has zero dependencies; Application depends only on Domain's abstractions (`IRepository<T>`).

## Folder Structure

```
SmartTaskManagementSystem/
├── backend/
│   ├── SmartTaskManagement.sln
│   └── src/{Domain,Application,Infrastructure,API}/
└── frontend/
    └── src/app/
        ├── core/          # singleton services, guards, interceptors, models
        ├── features/      # auth, dashboard, projects, tasks (lazy-loaded)
        └── shared/        # reusable components/pipes/directives
```

## Setup Instructions

### Backend

1. Requires .NET 9 SDK and SQL Server (or LocalDB) installed.
2. Set secrets (don't commit real values to `appsettings.json`):
   ```bash
   cd backend/src/API
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Secret" "$(openssl rand -base64 64)"
   dotnet user-secrets set "OpenAI:ApiKey" "sk-..."
   ```
3. Update `ConnectionStrings:DefaultConnection` in `appsettings.json` if not using LocalDB.
4. Create the initial migration and apply it:
   ```bash
   cd backend
   dotnet tool install --global dotnet-ef   # if not already installed
   dotnet ef migrations add InitialCreate -p src/Infrastructure -s src/API
   dotnet ef database update -p src/Infrastructure -s src/API
   ```
5. Run the API:
   ```bash
   dotnet run --project src/API
   ```
   Swagger UI: `https://localhost:{port}/swagger`. Health check: `/health`.

### Frontend

```bash
cd frontend
npm install
npm start
```
Runs on `http://localhost:4200` and calls the API at the URL configured in `src/environments/environment.ts`.

## API Overview

All responses use a consistent envelope: `{ success, message, data, errors }`.

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register`, `login`, `refresh-token`, `logout` |
| Projects | `GET /api/projects` (search/sort/paginate), `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` |
| Tasks | `GET /api/tasks` (filter by `projectId`, search/sort/paginate), `POST`, `PUT /{id}`, `PATCH /{id}/status`, `PATCH /{id}/assign`, `DELETE /{id}`, `POST /improve-description` |
| Dashboard | `GET /api/dashboard/stats` |

Role permissions: **Admin** — full access. **Project Manager** — full CRUD on projects they own and that project's tasks. **Team Member** — read access scoped to projects/tasks they're involved in, plus updating the status of tasks assigned to them.

## Security Notes

JWT access tokens are short-lived (15 min default) with rotating refresh tokens (7-day expiry, revoked on rotation and on logout). Passwords are hashed with ASP.NET Core Identity's PBKDF2 hasher. CORS is locked to the configured frontend origin. Global exception middleware ensures no unhandled exception leaks a stack trace to the client. Basic IP rate limiting is applied globally and tightened on `/auth/login` and `/auth/register`.

## What's Scaffolded vs. What You Should Extend

This repository is a complete, working skeleton demonstrating the required architecture and patterns end-to-end (Auth, Projects, Tasks, Dashboard, AI feature). Before submitting, you should:
- Generate the actual EF Core migration (needs a real `dotnet` environment — see Setup above).
- Add a seed/admin-promotion path (currently all self-registered users start as Team Member).
- Flesh out the remaining Angular list/detail views (edit forms, task detail page) following the existing component pattern.
- Add unit/integration tests (xUnit + WebApplicationFactory is a natural fit given `Program` is exposed as `public partial class`).
- Export the Postman collection / Swagger JSON as a deliverable once the API is running.
