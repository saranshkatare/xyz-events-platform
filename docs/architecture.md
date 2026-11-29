# XYZ Events Platform - Technical Architecture Document

## 1. Architectural Overview

The XYZ Events Platform is engineered following Clean Architecture principles, ensuring strict separation of concerns, domain-driven design, and independent testability across all layers.

```
+-----------------------------------------------------------------------+
|                           Client Layer                                |
|        React 18 + TypeScript + Vite + Tailwind CSS SPA                |
+-----------------------------------------------------------------------+
                                   |
                                   v  (JSON / REST / JWT Bearer)
+-----------------------------------------------------------------------+
|                   Presentation Layer: XyzEvents.API                   |
|   - Controllers (Auth, Events, Bookings, Users, Admin, Reports)       |
|   - Global Exception Handler (RFC 7807 ProblemDetails)                |
|   - Swagger / OpenAPI with Bearer Authorization                       |
|   - Health Check Endpoint (/health)                                   |
+-----------------------------------------------------------------------+
                                   |
                                   v
+-----------------------------------------------------------------------+
|               Application Layer: XyzEvents.Application                |
|   - DTOs and Response Contracts                                       |
|   - FluentValidation Request Validators                               |
|   - Application Services (Event, Booking, Notification, Report)       |
|   - Interfaces (UnitOfWork, Repositories, Identity, Email)            |
+-----------------------------------------------------------------------+
                |                                   |
                v                                   v
+-----------------------------------+   +-------------------------------+
|    Domain: XyzEvents.Domain       |   | Infrastructure: Infrastructure|
| - Entities (Event, Booking, User) |   | - ApplicationDbContext        |
| - Enums (Role, Status, Category)  |   | - EF Core & Code-First Migr.  |
| - Domain Business Exceptions      |   | - ASP.NET Identity & JWT Svc  |
| - Repository Interfaces           |   | - Unit of Work Implementation |
+-----------------------------------+   +-------------------------------+
                                                        |
                                                        v
                                        +-------------------------------+
                                        |  SQL Server / Azure SQL DB    |
                                        | - Unique Filtered Index       |
                                        | - RowVersion Concurrency      |
                                        +-------------------------------+
```

## 2. Authentication and Authorization Flow

1. **Identity & JWT**: Authentication is handled via ASP.NET Core Identity with PBKDF2 password hashing. Successful authentication produces short-lived HMAC-SHA256 JWT access tokens containing user ID, email, name, and role claims.
2. **Refresh Token Flow**: Upon token expiration, client applications submit their current access token and secure cryptographically-generated refresh token to `/api/auth/refresh` to obtain new credentials without interrupting user sessions.
3. **Role-Based Authorization**:
   - `SuperAdmin`: System-wide access, user role management, system settings configuration, cross-event reporting.
   - `EventOrganiser`: Full management of owned events, capacity adjustment, participant roster inspection, attendance marking, CSV export.
   - `Participant`: Browse published events, register for seats, join automated waitlists, view personal booking history, cancel registrations.

## 3. Concurrency Design & Anti-Duplicate Integrity

The system guarantees zero double-bookings, strict capacity enforcement, and anti-duplicate registration through multi-layered guards:

1. **Application-Layer Transactional Concurrency**:
   - Booking creation and cancellation are wrapped in explicit database transactions via `IUnitOfWork`.
   - Modifying capacity or bookings triggers a concurrency touch on the parent `Event` row's `RowVersion` concurrency token.
2. **Database-Layer Filtered Unique Index**:
   ```sql
   CREATE UNIQUE INDEX [IX_Bookings_EventId_UserId] 
   ON [Bookings] ([EventId], [UserId]) 
   WHERE [Status] IN (0, 1);
   ```
   This index ensures that active registrations (Confirmed = 0, Waitlisted = 1) for the same user and event cannot physically coexist in the database.
3. **FIFO Waitlist Promotion**:
   - When a confirmed booking is cancelled, the transaction queries the earliest active waitlist record (`ORDER BY WaitlistPosition ASC, BookedAtUtc ASC`) and promotes it to Confirmed within the exact same database transaction.
   - In-app notification and email dispatch alerts the promoted participant immediately.
