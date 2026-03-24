# MyMoneyTrackingBot — Implementation Plan

## MVP Scope

### MVP Features (must-have for a working bot)

- User auto-creation / upsert on every interaction
- Personal budget auto-created on first purchase
- Record a purchase via plain text message (e.g. `"500 groceries"`)
- Delete a purchase via `/delete` as a message reply
- Keyword-based categorization (Phase 1, rule-based)
- System categories seeded in the database
- Basic `/start` command with an introductory message
- Pre-shared API key authentication between Bot and API
- Polling update mode (suitable for development and small-scale production)
- Docker Compose stack (bot + api + postgres)
- Core unit tests for Domain and Application

### Non-MVP Features (deferred to Phase 5 or later)

- Shared / family budgets with multiple contributors
- Budget invitation flow (`/invite` + Send Contact)
- `/setbudget` command to switch the active budget for a chat
- `/summary` and `/summary this month` reporting commands
- `/export csv` export
- Budget spending threshold alerts (`PurchaseCreatedEvent` hook)
- Proactive monthly report notifications via `personal_chat_id`
- AI-assisted categorization (`OpenAiPurchaseCategorizationService`)
- Custom budget-specific category overrides
- Cross-budget multi-currency reporting (exchange rate API)
- JWT authentication for a future web dashboard
- Webhook update mode for production

---

## Phase 1 — Preparation

**Goal:** finalise all design artefacts and create a compilable solution skeleton before writing any real logic.

### 1.1 Documents & Specifications

- [x] **API Contract (OpenAPI spec)** — write an `openapi.yaml` covering all eight endpoints (6 MVP + 2 non-MVP):
  - `POST /users/ensure` _(MVP)_
  - `POST /purchases` _(MVP)_
  - `DELETE /purchases/by-message` _(MVP)_
  - `GET /budgets/{id}/summary` _(MVP)_
  - `POST /budgets` _(MVP)_
  - `PUT /chats/{telegramChatId}/active-budget` _(MVP)_
  - `DELETE /purchases/{id}` _(non-MVP — deferred to Phase 5, returns 501)_
  - `POST /budgets/{id}/members` _(non-MVP — deferred to Phase 5, implemented)_
- [x] **Database schema document** — finalise column types, constraints, and indexes (already in `ARCHITECTURE.md`; extract to `docs/DATABASE_SCHEMA.md` for easy reference)
- [x] **Telegram command list** — document every bot command and expected message format (`docs/BOT_COMMANDS.md`)
- [x] **Configuration reference** — document every `appsettings` key and required environment variable (`docs/CONFIGURATION.md`)

### 1.2 Solution Skeleton

- [x] Create `MyMoneyTrackingBot.sln`
- [x] Scaffold all source projects (empty class libraries / web app / worker service):
  - `src/MyMoneyTrackingBot.Domain` — Class Library
  - `src/MyMoneyTrackingBot.Application` — Class Library
  - `src/MyMoneyTrackingBot.Infrastructure` — Class Library
  - `src/MyMoneyTrackingBot.Api` — ASP.NET Core Web API
  - `src/MyMoneyTrackingBot.Bot` — .NET Worker Service
- [x] Scaffold all test projects:
  - `tests/MyMoneyTrackingBot.Domain.Tests` — xUnit
  - `tests/MyMoneyTrackingBot.Application.Tests` — xUnit
  - `tests/MyMoneyTrackingBot.Bot.Tests` — xUnit
- [x] Add project references following the dependency rule:
  - `Application` → `Domain`
  - `Infrastructure` → `Application`, `Domain`
  - `Api` → `Infrastructure`, `Application`
  - `Bot` → _(no src references; HTTP only)_
- [x] Add NuGet packages to each project:
  - `Domain`: none
  - `Application`: none (or `Microsoft.Extensions.DependencyInjection.Abstractions`)
  - `Infrastructure`: `Dapper`, `Npgsql`, `DbUp-PostgreSQL`, `Serilog.AspNetCore`
  - `Api`: `Swashbuckle.AspNetCore`, `Serilog.AspNetCore`
  - `Bot`: `Telegram.Bot`, `Serilog.Extensions.Hosting`
- [x] Add a minimal `docker-compose.yml` with a `postgres` service only (bot and api services added in Phase 4)
- [x] Add `.gitignore`, `global.json` (pinning .NET SDK version), `Directory.Build.props` (shared `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`)
- [x] Verify solution builds (`dotnet build`) and all tests run green (empty test suites)

---

## Phase 2 — Basic Implementation

**Goal:** implement all domain logic, application services, API controllers, and bot handler using **interfaces only** — no real database or HTTP calls. CI/CD pipeline set up and all unit tests written.

### 2.1 Domain Layer (`MyMoneyTrackingBot.Domain`)

- [x] Entities: `User`, `Chat`, `Budget`, `BudgetMember`, `Category`, `Purchase`
- [x] Value Objects: `Money`, `MessageReference`
- [x] Domain Events: `PurchaseCreatedEvent`, `PurchaseDeletedEvent`, `BudgetMemberAddedEvent`
- [x] Repository interfaces: `IUserRepository`, `IChatRepository`, `IPurchaseRepository`, `ICategoryRepository`, `IBudgetRepository`
- [x] Domain-level validation and guard clauses inside entity constructors / factory methods
- [x] Unit tests in `Domain.Tests` — entity invariants, value object equality, guard clauses

### 2.2 Application Layer (`MyMoneyTrackingBot.Application`)

#### 2.2.1 Service Interfaces and DTOs
- [x] Application interfaces: `IPurchaseCategorizationService`, `IUnitOfWork`
- [x] DTOs: `UserDto`, `PurchaseDto`, `BudgetDto`, `SummaryDto`, `ParseResult`
- [x] `AddApplication(IServiceCollection)` extension method

#### 2.2.2 Service Implementations (In-Memory / Mock)
- [x] Service implementations:
  - [x] `UserService.EnsureUserExists`
  - [x] `PurchaseService.RecordPurchase`
  - [x] `PurchaseService.DeletePurchaseByMessage`
  - [x] `BudgetService.CreateBudget`
  - [x] `BudgetService.GetBudgetSummary` _(MVP summary — total spend per category)_
  - [x] `BudgetService.AddMember` _(non-MVP — Phase 5, implemented)_
  - [x] `BudgetService.SetActiveBudgetForChat` _(non-MVP — Phase 5, implemented)_

#### 2.2.3 Additional Application Logic
- [x] Auto-create personal budget logic inside `PurchaseService.RecordPurchase` (first purchase path)
- [x] Unit tests in `Application.Tests` — mock all interfaces with `NSubstitute`; test every service method for happy path and error cases

### 2.3 API Layer (`MyMoneyTrackingBot.Api`)

- [x] `Program.cs` — register Application and Infrastructure service collections, configure Serilog, Swagger, problem-details middleware, API key authentication middleware
- [x] Minimal-API endpoints for all eight routes (6 MVP + 2 non-MVP)
- [x] Request / response model validation (using `FluentValidation`)
- [x] Global exception handler → Problem Details (RFC 7807) responses
- [x] Swagger UI reachable at `/swagger` in Development environment

### 2.4 Bot Layer (`MyMoneyTrackingBot.Bot`)

- [x] `IApiClient` interface — mirrors all eight API operations as `Task<T>` methods
- [x] `UpdateHandler` — routes incoming Telegram updates:
  - `/start` → greeting message
  - Plain text message → local regex parse → `POST /purchases` → reply with confirmation
  - `/delete` reply → `DELETE /purchases/by-message` → reply with confirmation
  - Every update calls `POST /users/ensure` (with `personalChatId` when from a private chat)
- [x] Lightweight local `RegexMessageParser` — parses `"500 groceries"` into `(Amount, Label)`
- [x] `Program.cs` — configure `Telegram.Bot`, typed `HttpClient` for `IApiClient`, Serilog, `BotOptions` / `ApiOptions`
- [x] Unit tests in `Bot.Tests` — mock `IApiClient` and `ITelegramBotClient`; test `UpdateHandler` routing and reply logic for each update type

### 2.5 CI/CD Pipeline

- [x] GitHub Actions workflow (`.github/workflows/ci.yml`):
  - Trigger: push and pull-request on `main`
  - Steps: `dotnet restore` → `dotnet build --no-restore` → `dotnet test --no-build`
  - Upload test results as artifact
- [x] GitHub Actions workflow (`.github/workflows/release.yml`):
  - Trigger: tag push (`v*`)
  - Build and push Docker images for `api` and `bot` to GitHub Container Registry (GHCR)

---

## Phase 3 — Infrastructure Implementation

**Goal:** implement all ports (repositories, services, parser) against real PostgreSQL; write infrastructure/integration tests.

### 3.1 Database Migrations (`MyMoneyTrackingBot.Infrastructure/Migrations/`)

- [x] Migration `001_initial_schema.sql` — create all six tables (`users`, `chats`, `categories`, `budgets`, `budget_members`, `purchases`) with all constraints
- [x] Migration `002_indexes.sql` — create all six indexes from the schema
- [x] Migration `003_seed_system_categories.sql` — seed system categories (Food, Transport, Health, Entertainment, Utilities, Other) with their keyword arrays
- [x] `DatabaseMigrator` class — applies migrations at startup using **DbUp**
- [x] `AddInfrastructure(IServiceCollection, IConfiguration)` extension method — registers all repositories, services, and `DatabaseMigrator`

### 3.2 Dapper Repositories

- [x] `DapperUserRepository` — `GetByTelegramUserId`, `Upsert`
- [x] `DapperChatRepository` — `Upsert`, `GetByTelegramChatId`, `SetActiveBudget`
- [x] `DapperBudgetRepository` — `GetById`, `GetActiveBudgetForChat`, `Create`, `AddMember`, `GetMembers`, `IsMember`
- [x] `DapperPurchaseRepository` — `Create`, `GetByMessageReference`, `DeleteByMessageReference`, `GetByBudget`, `Delete`
- [x] `DapperCategoryRepository` — `GetSystemCategories`, `GetByBudget`, `GetById`
- [x] `DapperUnitOfWork` — manages `NpgsqlConnection` and `NpgsqlTransaction` lifetime per request
- [x] `NpgsqlConnectionFactory` — creates connections from `DatabaseOptions`

### 3.3 Application Service Implementations (Infrastructure-side)

- [x] `KeywordCategorizationService` — lower-case label, find best keyword match across system categories, fallback to "Other"

### 3.4 Infrastructure Integration Tests

- [x] Add `tests/MyMoneyTrackingBot.Infrastructure.Tests` project
- [x] Use **Testcontainers** (`Testcontainers.PostgreSql`) to spin up a real PostgreSQL container per test class
- [x] Run migrations before each test class (`DatabaseMigrator`)
- [x] Integration tests for each repository (CRUD round-trips)
- [x] Integration tests for `KeywordCategorizationService` (known label → expected category)
- [x] Add infrastructure test run as a separate job in the CI workflow (requires Docker)

### 3.5 HTTP Client (`MyMoneyTrackingBot.Bot`)

- [x] `HttpApiClient` — concrete implementation of `IApiClient` using `HttpClient`; serialises requests, deserialises responses, maps HTTP error codes to typed exceptions
- [x] Retry policy on transient failures using `Microsoft.Extensions.Http.Resilience` (or Polly)
- [x] `ApiClientOptions` — base URL, API key, timeout

---

## Phase 4 — Connecting Parts Together (MVP)

**Goal:** wire everything up into a single running system and validate the two core scenarios end-to-end.

### 4.1 Docker Compose — Full Stack

- [ ] Add `api` service to `docker-compose.yml` (image built from `src/MyMoneyTrackingBot.Api/Dockerfile`)
- [ ] Add `bot` service (image built from `src/MyMoneyTrackingBot.Bot/Dockerfile`)
- [ ] Add `Dockerfile` for each service using .NET multi-stage builds
- [ ] Inject secrets via environment variables (`BOT_TOKEN`, `API_KEY`, `ConnectionStrings__Postgres`)
- [ ] Health-check on `api` so `bot` waits for it before starting

### 4.2 DI Wiring & Configuration

- [ ] `Api/Program.cs` — call `AddApplication()`, `AddInfrastructure()`, `AddApiAuthentication()`, run `DatabaseMigrator` at startup
- [ ] `Bot/Program.cs` — call `AddBotServices()`, register `HttpApiClient`, configure polling vs webhook via `BotOptions.UseWebhook`
- [ ] `appsettings.json` templates for both projects with placeholders; `appsettings.Development.json` with safe defaults

### 4.3 End-to-End Validation

- [ ] Manual smoke test — **Scenario 1**: send `"500 groceries"` in a private Telegram chat → bot replies `"✅ 500 — groceries (Food)"`
- [ ] Manual smoke test — **Scenario 2**: send any amount message, reply to it with `/delete` → bot replies `"🗑 Purchase deleted"`
- [ ] Manual smoke test — `/start` command works in both private and group chats
- [ ] Verify Swagger UI is accessible and all endpoints return expected responses via Swagger or `curl`
- [ ] Verify database rows after each smoke test (connect directly to Postgres via `docker compose exec`)

### 4.4 Logging & Observability

- [ ] Confirm Serilog enriches every log line with `TelegramUserId`, `ChatId`, `BudgetId` where applicable
- [ ] Confirm structured JSON logs are emitted to stdout (both services)
- [ ] Add a `GET /health` endpoint to the API (ASP.NET Core health checks)

---

## Phase 5 — Project Finalization

**Goal:** deliver all non-MVP features, harden for production, and complete documentation.

### 5.1 Shared / Family Budgets

- [x] `BudgetService.AddMember` — check caller is budget owner; create stub `User` if invited user has never interacted _(already implemented)_
- [x] `POST /budgets/{id}/members` endpoint wired end-to-end _(already implemented)_
- [x] `BudgetService.SetActiveBudgetForChat` — per-chat budget selection _(already implemented)_
- [x] `PUT /chats/{telegramChatId}/active-budget` endpoint wired end-to-end _(already implemented)_
- [ ] Bot: `/invite` command — prompt user to share contact; handle `contact` update type; call `AddMember`
- [ ] Bot: `/setbudget` command — list user's budgets; let user pick active one per chat (store mapping in a `chat_budgets` table or in-memory with TTL)
- [ ] Tests for multi-contributor purchase recording and deletion permissions

### 5.2 Summary & Reporting Commands

- [ ] `BudgetService.GetBudgetSummary` — full implementation with date-range filtering, totals per category, per-user breakdown
- [ ] Bot: `/summary` → current month summary; `/summary YYYY-MM` for a specific month
- [ ] API: `GET /budgets/{id}/summary?from=...&to=...` response model finalised
- [ ] _(Deferred)_ `/export csv` — stream CSV of purchases for the requested period

### 5.3 Proactive Notifications

- [ ] Bot: `NotificationService` — query API for all users with `personal_chat_id`; send monthly digest
- [ ] Add a `IHostedService` / cron-style trigger (e.g., using `Quartz.NET` or `PeriodicTimer`) in the Bot project
- [ ] API: endpoint to query users due for notification (or handle inside Bot directly via API calls)

### 5.4 AI-Assisted Categorization (Optional, Feature Flag)

- [ ] `OpenAiPurchaseCategorizationService` — calls GPT-4o-mini with system prompt listing known category names
- [ ] Register behind `UseAiCategorization` config flag in `AddInfrastructure()`
- [ ] Unit test comparing accuracy vs keyword-based service on a fixed test corpus

### 5.5 Webhook Mode

- [ ] `BotOptions.UseWebhook` flag — when `true`, register webhook URL at startup, disable polling
- [ ] Expose `POST /telegram/webhook` endpoint in the Bot project (or in the API) to receive updates
- [ ] Document public URL / reverse-proxy requirements

### 5.6 Production Hardening

- [ ] Add `tests/MyMoneyTrackingBot.Api.Tests` with full API integration tests using `WebApplicationFactory`
- [ ] Rate limiting on API endpoints (`Microsoft.AspNetCore.RateLimiting`)
- [ ] JWT authentication middleware (for a future web dashboard) added alongside API key auth
- [ ] `docker-compose.prod.yml` override — remove Swagger, set `ASPNETCORE_ENVIRONMENT=Production`, add resource limits
- [ ] Secrets management documentation (dotnet user-secrets locally; environment variables / Vault in production)
- [ ] README.md — quick-start guide, environment variable reference, how to run locally and in Docker

### 5.7 Remaining Documentation

- [ ] Update `ARCHITECTURE.md` with any decisions that changed during implementation
- [ ] `CONTRIBUTING.md` — branching strategy, PR checklist, running tests locally
- [ ] Changelog (`CHANGELOG.md`) for v1.0.0 release

---

## Summary Table

| Phase | Primary Output | MVP? |
|---|---|---|
| 1 — Preparation | Design docs, solution skeleton, Docker Compose (postgres) | Yes |
| 2 — Basic Implementation | Domain, Application, API, Bot (all using interfaces), CI/CD | Yes |
| 3 — Infrastructure | Dapper repos, DbUp migrations, seeded categories, integration tests | Yes |
| 4 — Connecting Parts | Full Docker stack, DI wiring, smoke-tested MVP scenarios | Yes |
| 5 — Finalization | Shared budgets, reports, notifications, AI categorization, production hardening | No |
