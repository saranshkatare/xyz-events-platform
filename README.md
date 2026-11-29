# XYZ Events Platform

Enterprise Event Management System (.NET 8 Full-Stack Capstone)

XYZ Events Platform is an individual capstone project built for the Wipro COE .NET Full Stack program. It provides centralized event lifecycle management, role-based access control, capacity tracking, anti-duplicate registration enforcement, and automated waitlist promotion for technical conferences, training sessions, workshops, webinars, and hackathons.

## Architecture and Technology Stack

- Backend API: ASP.NET Core Web API (.NET 8 LTS) using Clean Architecture (Domain, Application, Infrastructure, API).
- Authentication: ASP.NET Core Identity with HMAC-SHA256 JWT access tokens and secure refresh token rotation.
- Role-Based Access Control: SuperAdmin, EventOrganiser, and Participant roles with resource ownership validation.
- Database and ORM: Entity Framework Core with dual-provider architecture:
  - Local Development: Zero-configuration SQLite (`Data Source=XyzEvents.db`), enabling immediate local execution without requiring SQL Server LocalDB installation.
  - Production / Cloud: Azure SQL / Microsoft SQL Server with Repository and Unit of Work pattern and Code-First Migrations.
- Database Integrity: Unique filtered index on active bookings and optimistic concurrency tokens on event records.
- Frontend SPA: React 18, TypeScript, Vite, and Tailwind CSS.
- Testing Suite: xUnit, Moq, and FluentAssertions covering lifecycle rules, duplicate prevention, and waitlist promotion.
- CI/CD: GitHub Actions workflows for pull request validation and main branch automated deployment.
- Monitoring: ASP.NET Core Health Checks (/health) and Application Insights telemetry.

## System Layout

```
xyz-events-platform/
├── .github/
│   └── workflows/
│       ├── pr-ci.yml                # PR validation: restore, build, test, lint, frontend build
│       └── main-cd.yml              # Main deployment: build, test, package, deploy to Azure
├── docs/
│   ├── architecture.md              # Clean architecture diagram, auth flow, concurrency design
│   └── azure-deployment.md          # Step-by-step Azure provisioning and settings guide
├── src/
│   ├── XyzEvents.Domain/            # Entities, Enums, Domain Exceptions, Repository Interfaces
│   ├── XyzEvents.Application/       # DTOs, FluentValidation validators, Services, UnitOfWork Interface
│   ├── XyzEvents.Infrastructure/    # EF Core DbContext, Migrations, Identity, JWT, Repositories, Seeders
│   ├── XyzEvents.API/               # Controllers, Middleware, Program.cs, Health Checks, Swagger
│   └── xyz-events-web/              # React + TypeScript + Vite + Tailwind CSS SPA
├── tests/
│   └── XyzEvents.UnitTests/         # xUnit tests for Event lifecycle, capacity, duplicate prevention
├── .gitignore                       # Standard .NET, Node, VS Code, and secrets ignores
├── XyzEvents.sln
└── README.md
```

## Local Development Setup (Windows PowerShell)

### Prerequisites

- .NET 8.0 SDK
- Node.js (v20+) and npm
- Optional for production: Microsoft SQL Server or Azure SQL Database (SQLite is configured by default for zero-config local development)

### 1. Backend Configuration

1. Clone or navigate to the solution folder:
   ```powershell
   cd C:\Users\saran\.gemini\antigravity\scratch\xyz-events-platform
   ```
2. Restore NuGet dependencies and build solution:
   ```powershell
   dotnet restore XyzEvents.sln
   dotnet build -c Release XyzEvents.sln
   ```
3. Execute unit tests:
   ```powershell
   dotnet test XyzEvents.sln -c Release
   ```
4. Run the API:
   ```powershell
   dotnet run --project src/XyzEvents.API
   ```
   The API will listen on `http://localhost:5000`.
   - Access the React Single Page Application directly at `http://localhost:5000`.
   - Access Swagger UI at `http://localhost:5000/swagger`.
   - Access Health Check at `http://localhost:5000/health`.

### 2. Frontend SPA Setup

1. Open a new PowerShell terminal and navigate to the frontend directory:
   ```powershell
   cd src/xyz-events-web
   ```
2. Install dependencies:
   ```powershell
   npm install
   ```
3. Type-check and run the local development server:
   ```powershell
   npx tsc --noEmit
   npm run dev
   ```
   The application will start on `http://localhost:5173`.

### 3. Default Seed Credentials

Upon startup, the database is automatically seeded with initial roles and standard demo accounts:

- SuperAdmin: `admin@xyzevents.com` / `Admin@XYZ2026!`
- EventOrganiser: `organiser@xyzevents.com` / `Organiser@XYZ2026!`
- Participant: `participant@xyzevents.com` / `Participant@XYZ2026!`

## Core Modules & API Endpoints

### 1. Authentication & Users
- `POST /api/auth/register`: Register as a Participant or Event Organiser.
- `POST /api/auth/login`: Authenticate and obtain JWT access token and refresh token.
- `POST /api/auth/refresh`: Refresh expired JWT access token.
- `POST /api/auth/forgot-password`: Request password recovery instructions.
- `POST /api/auth/reset-password`: Reset account password with token.
- `GET /api/users/me`: Fetch current user profile.
- `PUT /api/users/me`: Update profile details.

### 2. Event Management
- `GET /api/events`: Paginated directory of events with category and search filters.
- `GET /api/events/{id}`: Detailed event data including remaining seats.
- `POST /api/events`: Create new event in Draft status (Organiser/Admin).
- `PUT /api/events/{id}`: Update event details and capacity (Organiser/Admin).
- `DELETE /api/events/{id}`: Delete unbooked or cancelled event.
- `POST /api/events/{id}/publish`: Publish draft event to open registration.
- `POST /api/events/{id}/cancel`: Cancel event and alert registered participants.

### 3. Booking Management & Capacity Control
- `POST /api/events/{id}/bookings`: Book confirmed seat or join waitlist automatically.
- `DELETE /api/bookings/{id}`: Cancel registration and trigger FIFO waitlist promotion.
- `GET /api/bookings/my-history`: View authenticated user booking history.
- `GET /api/events/{id}/bookings`: View event participant roster (Organiser/Admin).
- `PATCH /api/bookings/{id}/attendance`: Mark participant attendance (Organiser/Admin).

### 4. Reports & Analytics
- `GET /api/reports/dashboard`: Role-scoped KPIs (fill rate, turnout, status breakdown).
- `GET /api/reports/events/{id}/attendance`: Event attendance metrics and roster.
- `GET /api/reports/events/{id}/attendance-csv`: Export attendance report in CSV format.

### 5. Super Admin Controls
- `GET /api/admin/users`: View all system users.
- `PUT /api/admin/users/{id}/role`: Update user role permissions.
- `PUT /api/admin/users/{id}/status`: Activate or deactivate account.
- `GET /api/admin/settings`: View platform threshold configurations.
- `PUT /api/admin/settings/{key}`: Update system setting value.

## Concurrency and Waitlist Logic

1. Anti-Duplicate Index: Enforced via a unique filtered database index on `(EventId, UserId)` where `Status IN ('Confirmed', 'Waitlisted')`.
2. Concurrency Checks: Handled via Unit of Work explicit database transactions and RowVersion tokens on the Event entity.
3. Automated FIFO Promotion: When a confirmed booking is cancelled, the earliest waitlisted participant (ordered by waitlist position and booking timestamp) is promoted to confirmed status within the same transaction.

## CI/CD Pipeline

- Pull Request CI (`.github/workflows/pr-ci.yml`): Runs on pull requests to `main` and `develop`. Restores NuGet packages, builds in Release mode, runs all 24 xUnit tests with code coverage, runs frontend type-checking, and verifies the production bundle build.
- Main CD (`.github/workflows/main-cd.yml`): Triggers on pushes to `main`. Builds, tests, packages the API and SPA, and publishes artifacts to Azure App Service with automated health verification.
