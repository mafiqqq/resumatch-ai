# AI_CONTEXT.md


# ResuMatch AI - Project Overview

ResuMatch AI is an intelligent job application assistant that helps users tailor their professional documents (resumes and cover letters) to specific job descriptions using AI.

## 🚀 Core Idea
The application allows users to:
1. **Manage a Master Profile**: Store education, work experience, and skills in a centralized location.
2. **AI-Powered Tailoring**: Paste a job description and generate a resume and cover letter specifically optimized for that role.
3. **Application Tracking**: Record every application, track its progress (Applied, Interviewing, etc.), and view pipeline analytics.
4. **Document Repository**: Access a master list of all applied jobs and redownload tailored documents at any time.

## 2. Architecture
The project follows a **Clean Architecture** pattern with a decoupled React frontend and ASP.NET Core backend.

### Backend (`/Backend`)
- **ResuMatch.Domain**: Contains core entities (`User`, `UserProfile`, `JobApplication`, etc.) and domain logic. Has zero dependencies on other projects.
- **ResuMatch.Application**: Orchestrates business logic via services (`ApplicationService`) and AI agents (`ResumeAgent`, `CoverLetterAgent`). Defines DTOs and interfaces (`IAppDbContext`, `IStatusNotifier`). References **Domain**.
- **ResuMatch.Infrastructure**: Implements cross-cutting concerns: EF Core Persistence (`AppDbContext`), Background Processing (`ApplicationProcessingService`), File Generation (QuestPDF/OpenXML), and Security (`AesEncryptionHelper`, `JwtService`). References **Application**.
- **ResuMatch.API**: The entry point. Handles HTTP requests, CORS, and Auth middleware. References **Infrastructure** and **Application**.

### Communication Flow
- **Request Flow**: `API` -> `Application Service` -> `Infrastructure (DB/Agents)`.
- **Async Pipeline**: When a job application is created, it is enqueued into an in-memory `Channel<Guid>`. A `BackgroundService` picks it up, runs the AI agents, generates files, and notifies the client via **Server-Sent Events (SSE)**.

## 3. Tech Stack
### Backend
- **Runtime**: .NET 9.0
- **Database**: PostgreSQL (via `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.*)
- **Auth**: JWT with **HttpOnly Cookies** (Secure, SameSite=Strict)
- **Hashing**: BCrypt.Net-Next 4.1.0
- **PDF Generation**: QuestPDF 2024.10.4 (Community License)
- **DOCX Generation**: DocumentFormat.OpenXml 3.2.0
- **Documentation**: Swagger/OpenAPI (Swashbuckle 6.5.0)

### Frontend
- **Framework**: React 18.3.1 (with TypeScript 5.8.3)
- **Build Tool**: Vite 5.4.19
- **Styling**: Tailwind CSS 3.4.17 + shadcn/ui
- **State Management**: React Context (Auth) + TanStack Query 5.83.0 (Data)
- **Animations**: Framer Motion 12.38.0
- **Charts**: Recharts 3.8.1

### Infrastructure & Dev Tools
- **Environment**: Local Development (PostgreSQL on localhost:5432)
- **Storage**: Local filesystem (paths stored in DB)

## 4. Domain Model
- **User**: Identity entity. `Id`, `Email`, `PasswordHash`. (One-to-One with `UserProfile`).
- **UserProfile**: Personal data. `FullName`, `Phone` (AES Encrypted in DB), `Summary`, `Skills` (List<string>).
- **WorkExperience**: `JobTitle`, `CompanyName`, `BulletPoints` (List<string>), `StartMonth/Year`, `EndMonth/Year`, `IsCurrent`. (Many-to-One with `UserProfile`).
- **Education**: `ProgrammeName`, `InstitutionName`, `StartYear`, `EndYear`. (Many-to-One with `UserProfile`).
- **JobApplication**: The core transaction. `JobDescription`, `JobTitle`, `CompanyName`, `Status`, `TailoredResumeJson`, `CoverLetter`, `ResumePath`, `CoverLetterPath`.
- **JobApplicationStatus (Enum-like)**: `Pending`, `Processing`, `Completed`, `Failed`.

## 5. API Reference
### Auth (`/api/auth`)
- **POST /api/auth/register** — Creates user; sets `jwt` HttpOnly cookie. Auth: Not required.
- **POST /api/auth/login** — Validates credentials; sets `jwt` HttpOnly cookie. Auth: Not required.
- **POST /api/auth/logout** — Clears `jwt` cookie. Auth: Not required.

### Profile (`/api/profile`)
- **GET /api/profile** — Fetches full profile with experiences/education. Auth: Required.
- **PUT /api/profile/basic-info** — Updates Name, Email, Phone. Auth: Required. Returns updated object.
- **PUT /api/profile/summary** — Updates professional summary. Auth: Required.
- **PUT /api/profile/skills** — Updates skills list. Auth: Required.
- **POST /api/profile/experiences** — Adds work experience. Auth: Required.
- **POST /api/profile/education** — Adds education entry. Auth: Required.

### Applications (`/api/applications`)
- **GET /api/applications** — Lists user's applications (metadata only). Auth: Required.
- **POST /api/applications** — Creates application (Status: Pending). Auth: Required.
- **POST /api/applications/{id}/generate** — Manual trigger for AI pipeline. Auth: Required.
- **GET /api/applications/{id}/status** — Polling for status. Auth: Required.
- **GET /api/applications/{id}/status/stream** — SSE stream for real-time status update. Auth: Required.
- **GET /api/applications/{id}/resume/view** — View PDF in browser. Auth: Required.

## 6. Project Conventions & Rules
- **Thin Controllers**: Controllers only handle HTTP concerns and call services.
- **Naming**: Use PascalCase for C# classes/methods, camelCase for JSON/JS.
- **DTOs**: Always use DTOs for requests/responses; never expose Domain Entities directly.
- **Logic Location**: Business logic belongs in `ApplicationService`. Background logic in `ApplicationProcessingService`.
- **Error Handling**: Use standard HTTP status codes (400, 401, 404, 409). Return JSON error objects `{ "error": "message" }`.
- **Logging**: Use `ILogger` for structured logging in the backend.

## 7. Key Architectural Decisions (ADRs)
- **Cookie-based Auth** → Switched from localStorage to HttpOnly cookies to prevent XSS-based token theft.
- **Identity vs Profile Split** → Moved `FullName` and `Phone` from `User` to `UserProfile` to keep the auth entity lightweight and secure.
- **AES Column-Level Encryption** → Phone numbers are encrypted in the database via an EF Core `ValueConverter` for privacy compliance.
- **Async Processing Pipeline** → AI generation is moved to a background worker to prevent HTTP timeouts and allow real-time status updates via SSE.
- **Attempt-Based Rate Limiting** → Free users are limited to 3 AI generations per calendar day (UTC). Stored in a `UserUsages` table (PostgreSQL). Resets at UTC midnight — no background job needed, the date column is the reset mechanism. Token tracking fields are reserved in the schema for future enforcement. Limit is checked in `ApplicationService` before enqueuing, and incremented on submission (not on completion) to prevent pipeline abuse.

## 8. Current Implementation Status
- **Fully Implemented**: Auth (Cookie-based), Profile management (CRUD + Basic Info), Application listing, Database schema (Postgres), Phone encryption.
- **Partially Implemented**: AI Pipeline (Worker is wired up, agents make real HTTP calls to OpenRouter and return real generated content. Token usage (`usage.prompt_tokens`, `usage.completion_tokens`, `usage.total_tokens`) is available in responses and can be captured. File Generation (QuestPDF/OpenXML logic exists but requires template polishing)).
- **Not Started**: Analytics dashboard (Sankey charts on frontend), Advanced document editing.

## 9. What To Always Keep In Mind
- **CORS**: Ensure `AllowCredentials()` is enabled in `Program.cs` as the frontend uses `credentials: 'include'`.
- **SSE Streams**: Browser `EventSource` doesn't send headers; the backend intercepts the `jwt` cookie in `OnMessageReceived` (see `Program.cs`).
- **PII Protection**: Never log or return the `PasswordHash`. Ensure `Phone` is handled via the `ValueConverter`.
- **Mobile First**: All frontend changes must be verified for mobile responsiveness using Tailwind breakpoints.
