# MyMoneyTrackingBot — Architecture

## Overview

A money tracking Telegram bot implemented as a **.NET monorepo** using **Clean Architecture** principles. The system consists of three parts:

1. **Telegram Bot** — listens to 1-on-1 and group chats, parses messages and calls the Backend API
2. **Backend API** — ASP.NET Core Web API; the single source of truth for all business logic and data access
3. **PostgreSQL Database** — persists all data

The Bot is a **thin client** — it only parses Telegram updates and translates them into HTTP calls to the API. All use cases, domain logic, and data access live in the API backend.

---

## Solution Structure

```
MyMoneyTrackingBot.sln
│
├── docs/
│   ├── ARCHITECTURE.md
│   ├── DATABASE_SCHEMA.md
│   ├── BOT_COMMANDS.md
│   ├── CONFIGURATION.md
│   └── openapi.yaml
│
├── src/
│   ├── MyMoneyTrackingBot.Domain/          # Entities, Value Objects, Domain Events, Repository interfaces
│   ├── MyMoneyTrackingBot.Application/     # Use Cases, Application interfaces, DTOs
│   ├── MyMoneyTrackingBot.Infrastructure/  # Dapper repositories, Categorization, SQL migrations
│   ├── MyMoneyTrackingBot.Api/             # ASP.NET Core Web API — composition root for backend
│   └── MyMoneyTrackingBot.Bot/             # Telegram bot — .NET Worker Service, thin HTTP client
│
├── tests/
│   ├── MyMoneyTrackingBot.Domain.Tests/
│   ├── MyMoneyTrackingBot.Application.Tests/
│   └── MyMoneyTrackingBot.Bot.Tests/
│
└── docker-compose.yml
```

**Dependency rule** (outer layers depend on inner layers only):

```
Domain  ←  Application  ←  Infrastructure  ←  Api
                                               ↑
                                    Bot (HTTP client only)
```

The `Bot` project does **not** reference `Application` or `Infrastructure`. It only knows the API's HTTP contract (request/response DTOs, which can be extracted into a shared `MyMoneyTrackingBot.Contracts` library if needed).

---

## Layer Details

### 1. Domain — `MyMoneyTrackingBot.Domain`

Pure C# class library with no external dependencies.

#### Entities

| Entity | Key Fields |
|---|---|
| `User` | `Id` (Guid), `TelegramUserId` (long), `TelegramUsername`, `PersonalChatId` (long?, nullable), `CreatedAt` |
| `Chat` | `Id` (Guid), `TelegramChatId` (long), `IsGroup` (bool), `Title?`, `ActiveBudgetId` (Guid?, nullable → Budget) |
| `Budget` | `Id` (Guid), `Name`, `OwnerId` (Guid → User), `Currency` (string, e.g. `"USD"`), `CreatedAt` |
| `BudgetMember` | `BudgetId` (Guid), `UserId` (Guid), `Role` (Owner/Contributor), `JoinedAt` |
| `Category` | `Id` (Guid), `Name`, `Keywords` (string[]), `IsSystem` (bool) |
| `Purchase` | `Id` (Guid), `BudgetId` (Guid), `UserId` (Guid), `ChatId` (Guid), `CategoryId` (Guid), `Amount` (decimal), `Label`, `Comment` (string?, nullable), `TelegramMessageId` (long), `CreatedAt` |

A **Budget** is the central grouping unit. Each purchase belongs to a budget, not just a user. A personal budget has one member; a family budget has multiple contributors. All members can view and delete purchases in shared budgets.

#### Value Objects

- `Money` — Amount + Currency resolved from the owning Budget (purchases do not carry their own currency field)
- `MessageReference` — `(TelegramChatId, TelegramMessageId)` used to look up purchases from a Telegram reply

#### Domain Events

- `PurchaseCreatedEvent`
- `PurchaseDeletedEvent`
- `BudgetMemberAddedEvent`

#### Repository Interfaces (Ports)

Defined in Domain, implemented in Infrastructure:

- `IUserRepository` — `GetByTelegramUserIdAsync`, `UpsertAsync`
- `IChatRepository` — `UpsertAsync`, `GetByTelegramChatIdAsync`, `SetActiveBudgetAsync(chatId, budgetId)`
- `IPurchaseRepository` — `CreateAsync`, `GetByIdAsync`, `DeleteAsync`
- `ICategoryRepository` — `GetByChatBudgetAsync`
- `IBudgetRepository` — `CreateAsync`, `AddMemberAsync`, `GetByIdAsync`, `GetActiveBudgetForChatAsync(chatId)`, `GetPersonalBudgetForUserAsync(userId)`

---

### 2. Application — `MyMoneyTrackingBot.Application`

Orchestrates use cases. References Domain only. No MediatR — plain service classes with explicit interfaces to avoid licensing concerns.

#### Use Cases (Service Classes)

| Service | Methods |
|---|---|
| `UserService` | `EnsureUserExistsAsync(telegramUserId, username, personalChatId?)` → `UserDto` |
| `PurchaseService` | `RecordPurchaseAsync(...)` → `PurchaseDto`<br>`DeletePurchaseByMessageAsync(telegramChatId, referencedMessageId, requestingUserId)` → `int` (count of deleted purchases) |
| `BudgetService` | `CreateBudgetAsync(userId, name, currency)` → `BudgetDto`<br>`AddMemberAsync(budgetId, invitedUserId, requestingUserId)` → `bool`<br>`GetBudgetSummaryAsync(budgetId, requestingUserId, dateRange)` → `SummaryDto`<br>`SetActiveBudgetForChatAsync(telegramChatId, budgetId, requestingUserId)` |

#### Application Interfaces (Ports)

Defined in Application, implemented in Infrastructure:

- `IPurchaseCategorizationService` — `Task<Category> CategorizePurchaseAsync(string label)`
- `IMessageParser` — `ParseResult? Parse(string text)` → `(decimal Amount, string Label, string? Comment)?`
- `IUnitOfWork` — wraps `NpgsqlConnection` and `NpgsqlTransaction` lifetime; used by all service methods (`UserService`, `PurchaseService`, `BudgetService`) to ensure multi-step writes are atomic

DTOs and result types belong to the Application layer and are the only objects crossing the Application → API boundary.

---

### 3. Infrastructure — `MyMoneyTrackingBot.Infrastructure`

Implements all ports. References Application and Domain. Uses **Dapper** with the **Npgsql** driver — no ORM.

| Concern | Implementation |
|---|---|
| Data access | **Dapper** + **Npgsql** — raw SQL with typed mapping |
| Database | **PostgreSQL 16** |
| Repositories | `DapperUserRepository`, `DapperPurchaseRepository`, `DapperCategoryRepository`, `DapperBudgetRepository` |
| Categorization | `KeywordCategorizationService` (rule-based, Phase 1) |
| Message Parser | `RegexMessageParser` — matches patterns like `500 groceries`, `12.50 coffee` |
| Migrations | **DbUp** (or plain SQL scripts applied at startup) stored in `Infrastructure/Migrations/` |
| Logging | **Serilog** (Console + File sinks; optionally Seq) |
| Configuration | `appsettings.json` + environment variable overrides, `IOptions<T>` pattern |

#### Database Schema

```sql
users (
    id                 UUID PRIMARY KEY,
    telegram_user_id   BIGINT UNIQUE NOT NULL,
    telegram_username  TEXT,
    personal_chat_id   BIGINT UNIQUE,        -- 1-on-1 chat with the bot; NULL until user starts a private chat
    created_at         TIMESTAMPTZ NOT NULL DEFAULT now()
)

chats (
    id               UUID PRIMARY KEY,
    telegram_chat_id BIGINT UNIQUE NOT NULL,
    is_group         BOOLEAN NOT NULL DEFAULT false,
    title            TEXT,
    active_budget_id UUID REFERENCES budgets(id)  -- NULL until first purchase; set via SetActiveBudgetAsync
)

categories (
    id         UUID PRIMARY KEY,
    budget_id  UUID REFERENCES budgets(id),  -- NULL = system/base category; set = budget-specific override
    name       TEXT NOT NULL,
    keywords   JSONB NOT NULL DEFAULT '[]',
    is_system  BOOLEAN NOT NULL DEFAULT false,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
)

budgets (
    id         UUID PRIMARY KEY,
    name       TEXT NOT NULL,
    owner_id   UUID NOT NULL REFERENCES users(id),
    currency   CHAR(3) NOT NULL DEFAULT 'USD',
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
)

budget_members (
    budget_id UUID NOT NULL REFERENCES budgets(id),
    user_id   UUID NOT NULL REFERENCES users(id),
    role      TEXT NOT NULL CHECK (role IN ('owner', 'contributor')),
    joined_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (budget_id, user_id)
)

purchases (
    id                  UUID PRIMARY KEY,
    budget_id           UUID NOT NULL REFERENCES budgets(id),
    user_id             UUID NOT NULL REFERENCES users(id),
    chat_id             UUID NOT NULL REFERENCES chats(id),
    category_id         UUID NOT NULL REFERENCES categories(id),
    amount              NUMERIC(18, 2) NOT NULL,
    label               TEXT NOT NULL,
    comment             TEXT,
    telegram_message_id BIGINT NOT NULL,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now()
)
```

**Indexes:**
- `purchases(budget_id, created_at DESC)` — budget summary queries
- `purchases(user_id, created_at DESC)` — per-user history queries
- `purchases(chat_id, telegram_message_id)` — reply-based delete lookup
- `budget_members(user_id)` — look up all budgets for a user
- `categories(budget_id, name)` — budget-scoped category lookup (NULL budget_id = system categories)
- `chats(active_budget_id)` — active budget resolution per chat

---

### 4. API — `MyMoneyTrackingBot.Api` (Backend)

**ASP.NET Core Web API** — composition root for the backend. References Application and Infrastructure.

#### Endpoints

| Method | Path | Description |
|---|---|---|
| `POST` | `/users/ensure` | Upsert a Telegram user |
| `POST` | `/purchases` | Record a new purchase |
| `DELETE` | `/purchases/by-message` | Delete purchase by Telegram message reference |
| `DELETE` | `/purchases/{id}` | Delete purchase by ID |
| `GET` | `/budgets/{id}/summary` | Get budget summary (with optional date range) |
| `POST` | `/budgets` | Create a new budget (name + currency required) |
| `POST` | `/budgets/{id}/members` | Add a contributor to a budget |
| `PUT` | `/chats/{telegramChatId}/active-budget` | Switch the active budget for a chat |

- Swagger/OpenAPI via Swashbuckle
- API key or JWT authentication (bot uses a pre-shared API key; future dashboard uses JWT)

---

### 5. Bot — `MyMoneyTrackingBot.Bot` (Thin Telegram Client)

**.NET Worker Service** (`BackgroundService`). References **no Application or Domain projects** — communicates with the API exclusively over HTTP.

- Uses the **`Telegram.Bot`** NuGet package
- Uses `HttpClient` (via typed client / `IApiClient` wrapper) to call the backend API
- **Polling** mode for local development; **Webhook** mode for production
- `UpdateHandler` routes incoming `Message` updates:
  - Plain text → parse locally with a lightweight regex → `POST /purchases`
  - `/delete` reply → extract `reply_to_message.message_id` → `DELETE /purchases/by-message`
  - Every update from a **private chat** includes the chat ID in `POST /users/ensure` so `personal_chat_id` is captured and kept up to date
- Sends confirmation or error replies back via `ITelegramBotClient`

> **Note:** The `IMessageParser` / `RegexMessageParser` can optionally be duplicated as a tiny local helper in the Bot project (no domain logic, just parsing `"500 groceries"` into amount + label) to avoid making a round-trip to the API just to parse text.

---

## Data Flow for Core Scenarios

### Scenario 1 — Record a Purchase (`"500 groceries"`)

```
Telegram
  │  Update (Message)
  ▼
Bot: UpdateHandler.HandleMessageAsync
  │  Local regex parse: "500 groceries" → { Amount: 500, Label: "groceries" }
  │  POST /users/ensure  { telegramUserId, username }  →  { userId }
  │  POST /purchases     { userId, telegramChatId, amount, label, telegramMessageId }
  ▼
API: PurchasesController → PurchaseService.RecordPurchaseAsync
  │  IPurchaseCategorizationService.CategorizePurchaseAsync("groceries") → Category: "Food"
  │  GetActiveBudgetForChatAsync(chatId) → if None: GetPersonalBudgetForUserAsync(userId)
  │    → if None: CreatePersonalBudgetAsync + SetActiveBudgetAsync(chatId, budgetId)
  │  INSERT INTO purchases ... (via DapperPurchaseRepository)
  ▼
PostgreSQL
  ▼
API returns: PurchaseDto { id, category: "Food", amount: 500, label: "groceries" }
  ▼
Bot replies: "✅ 500 — groceries (Food)"
```

### Scenario 2 — Delete Purchases (`/delete` as a reply)

```
Telegram
  │  Update (Message: text="/delete", reply_to_message.message_id=42)
  ▼
Bot: UpdateHandler detects /delete + reply present
  │  DELETE /purchases/by-message  { telegramChatId, referencedMessageId=42, requestingUserId }
  ▼
API: PurchasesController → PurchaseService.DeletePurchaseByMessageAsync
  │  SELECT all purchases WHERE chat_id = ... AND telegram_message_id = 42
  │  Verify requestingUser is a member of the budget (checked on the first row; all rows share the same budget)
  │  DELETE FROM purchases WHERE chat_id = ... AND telegram_message_id = 42
  ▼
PostgreSQL
  ▼
API returns: 200 { deletedCount: N }
  ▼
Bot replies: "🗑 Purchase deleted."  (N=1)
         or: "🗑 3 purchases deleted."  (N>1)
```

### Scenario 3 — Family Budget with Two Contributors

```
User A creates a budget:
  POST /budgets  { name: "Family", userId: A, currency: "EUR" }  →  { budgetId }

User A invites User B:
  POST /budgets/{budgetId}/members  { invitedUserId: B }

Both A and B send purchases → both recorded under the same budgetId,
all amounts stored in EUR (the budget's base currency)

Either A or B can run /delete on each other's messages (both are budget members)

GET /budgets/{budgetId}/summary  →  combined SummaryDto in EUR for both contributors
```

---

## Categorization Strategy

### Phase 1 — Rule-based (`KeywordCategorizationService`)

- Each `Category` has a `keywords` JSONB array (e.g., `["groceries", "supermarket", "продукты"]`)
- On categorize: lower-case the label, find the category whose keyword list contains the best match
- Fallback: system `"Other"` category
- ✅ Zero latency, no external dependencies, fully testable, no cost
- ⚠️ Requires manual keyword maintenance

### Phase 2 — AI-assisted (optional, behind a feature flag)

- Swap in `OpenAiPurchaseCategorizationService` behind the same `IPurchaseCategorizationService` interface
- Sends the label to a model (e.g., GPT-4o-mini) with a system prompt listing known categories
- Controlled by `UseAiCategorization` config flag
- ✅ Handles typos, multi-language, novel labels
- ⚠️ Adds latency and per-call cost

---

## Infrastructure Concerns

| Concern | Approach |
|---|---|
| DI Composition Root | `Program.cs` in Api and Bot; `IServiceCollection` extension methods per layer (`AddApplication()`, `AddInfrastructure()`, `AddBotServices()`) |
| Configuration | `BotOptions` (token, API base URL, API key), `DatabaseOptions` (connection string), `CategorizationOptions` |
| Logging | Serilog with `TelegramUserId`, `ChatId`, and `BudgetId` enriched in every log scope |
| Error handling | Global try/catch in Bot's `UpdateHandler`; API uses problem details middleware; user notified gracefully |
| Migrations | SQL scripts applied at startup via **DbUp**; scripts stored in `Infrastructure/Migrations/` |
| Containerisation | `docker-compose.yml` with `bot`, `api`, and `postgres` services |
| Secrets | `dotnet user-secrets` locally; environment variables / Vault in production |

---

## Key Architectural Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Bot ↔ API communication | HTTP (typed `HttpClient`) | Avoids MediatR licensing concerns; clean separation; Bot is independently deployable |
| ORM | Dapper + Npgsql (raw SQL) | Lightweight, explicit, no magic, full control over queries and JSONB |
| Database | PostgreSQL | JSONB for category keywords, strong ACID, free, excellent Npgsql driver |
| Use case orchestration | Plain service classes | No MediatR dependency; simpler, no licensing issues, easy to test |
| Budget model | First-class `Budget` entity with `BudgetMembers` | Supports both personal and multi-contributor (e.g., family) budgets without schema changes |
| Categorization | Rule-based first | Deterministic, testable, zero cost; AI swappable via interface |
| Bot update mode | Polling → Webhook | Polling for dev simplicity; webhook for production scalability |
| Monorepo | Single `.sln` | Shared types, no versioning friction; can split to microservices later |

---

## Further Considerations

1. **Budget invitation flow** — User A runs `/invite` in a chat, then uses Telegram's native **Send Contact** UI to share User B's contact. The bot receives a `contact` update containing User B's `UserId` (Telegram user ID). This is then passed to `POST /budgets/{id}/members`. If User B has never interacted with the bot before, a stub `User` record is created and enrolled in the budget; the record is fully activated on User B's first message to the bot.
2. **Default budget assignment** — When a user sends their first purchase, a personal budget is auto-created for them. Switching the active budget for a chat could be done with a `/setbudget` command.
3. **Multi-currency support** — Each budget has a single `currency` (ISO 4217, e.g. `"USD"`, `"EUR"`). All purchases in that budget are stored in that currency. Cross-budget reporting in a unified currency would require exchange rate conversion via an external API, which can be added later without schema changes.
4. **Summary & reporting commands** — `/summary`, `/summary this month`, `/export csv` are natural next features. `BudgetService.GetBudgetSummaryAsync` is the extension point.
5. **Budget alerts** — `PurchaseCreatedEvent` is a ready hook for future budget-threshold notifications.
6. **Hierarchical category dictionary** — Categories form a two-level hierarchy: a set of **system categories** (`is_system = true`) acts as the shared base available to every budget (e.g. Food, Transport, Health). Each budget can additionally define its own **custom categories** that extend or override the base set, linked via a `budget_id` foreign key on the `categories` table (NULL for system categories). During categorization, `IPurchaseCategorizationService` checks budget-specific categories first, then falls back to system categories. This requires a `budget_id UUID REFERENCES budgets(id)` column (nullable) on the `categories` table and a composite index on `(budget_id, name)`.
7. **Proactive notifications (e.g. monthly reports)** — Telegram bots can only initiate messages in chats the user has already opened. `personal_chat_id` on the `User` record stores the ID of that private chat and is populated the first time the user messages the bot directly. A future `NotificationService` can query all users with a non-null `personal_chat_id` and send reports or alerts via the Bot's `ITelegramBotClient`. Users who have only ever interacted in group chats will not receive proactive messages until they start a private conversation with the bot.
