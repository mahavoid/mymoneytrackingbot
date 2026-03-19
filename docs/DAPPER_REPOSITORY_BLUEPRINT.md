# Dapper Repository Blueprint

> Architectural blueprint for implementing Dapper repositories. Uses `DapperPurchaseRepository` as the reference example because it exercises every pattern the project needs: single-row inserts, lookups by composite natural key, filtered range queries, single-row deletes, and bulk deletes.

---

## Table of Contents

1. [Prerequisites](#1-prerequisites)
2. [File & Namespace Layout](#2-file--namespace-layout)
3. [Connection Management Strategy](#3-connection-management-strategy)
4. [Entity-to-Row Mapping Decisions](#4-entity-to-row-mapping-decisions)
5. [SQL Command Abstraction](#5-sql-command-abstraction)
6. [Purchase SQL Commands](#6-purchase-sql-commands)
7. [`DapperPurchaseRepository`](#7-dapperpurchaserepository)
8. [`NpgsqlConnectionFactory`](#8-npgsqlconnectionfactory)
9. [`DapperUnitOfWork`](#9-dapperunitofwork)
10. [DI Registration](#10-di-registration)
11. [Integration Tests](#11-integration-tests)
12. [Checklist](#12-checklist)
13. [Patterns to Replicate for Other Repositories](#13-patterns-to-replicate-for-other-repositories)

---

## 1. Prerequisites

| Item | Location | Status |
|---|---|---|
| `IPurchaseRepository` interface | `Domain/Repositories/IPurchaseRepository.cs` | Done |
| `Purchase` entity with private setters and factory method | `Domain/Entities/Purchase.cs` | Done |
| `MessageReference` value object | `Domain/ValueObjects/MessageReference.cs` | Done |
| `Option<T>` (Optional NuGet) used for nullable fields | throughout Domain | Done |
| `IUnitOfWork` interface | `Application/Abstractions/IUnitOfWork.cs` | Done |
| Migration `001_initial_schema.sql` (creates `purchases` table) | `Infrastructure/Migrations/` | Done |
| Migration `002_indexes.sql` (creates indexes) | `Infrastructure/Migrations/` | Done |
| NuGet packages `Dapper` + `Npgsql` in Infrastructure | `Infrastructure.csproj` | Done |

---

## 2. File & Namespace Layout

```
src/MyMoneyTrackingBot.Infrastructure/
├── Data/
│   ├── NpgsqlConnectionFactory.cs
│   ├── DapperUnitOfWork.cs
│   └── DatabaseOptions.cs
├── SqlCommands/
│   ├── SqlCommandBase.cs
│   └── Purchases/
│       ├── PurchaseRow.cs
│       ├── InsertPurchaseSqlCommand.cs
│       ├── InsertPurchase.sql
│       ├── SelectPurchasesByMessageReferenceSqlCommand.cs
│       ├── SelectPurchasesByMessageReference.sql
│       ├── DeletePurchasesByMessageReferenceSqlCommand.cs
│       ├── DeletePurchasesByMessageReference.sql
│       ├── SelectPurchasesByBudgetSqlCommand.cs
│       ├── SelectPurchasesByBudget.sql
│       ├── DeletePurchaseByIdSqlCommand.cs
│       └── DeletePurchaseById.sql
├── Repositories/
│   ├── DapperPurchaseRepository.cs
│   ├── DapperUserRepository.cs           # (future)
│   ├── DapperChatRepository.cs           # (future)
│   ├── DapperBudgetRepository.cs         # (future)
│   └── DapperCategoryRepository.cs       # (future)
├── Migrations/
│   └── (existing files)
├── Stubs/
│   └── (existing stub files — kept for unit-test DI)
└── DependencyInjection.cs
```

Namespaces follow the folder structure: `Infrastructure.Data`, `Infrastructure.SqlCommands`, `Infrastructure.SqlCommands.Purchases`, `Infrastructure.Repositories`.

All `.sql` files are **embedded resources** (wildcard `SqlCommands\**\*.sql` in `.csproj`). Each command class reads its companion `.sql` file via `Assembly.GetManifestResourceStream()`.

---

## 3. Connection Management Strategy

All repositories receive the connection and transaction from `DapperUnitOfWork` rather than creating their own connections. This ensures multiple repository calls within a single service method share one transaction, and prevents connection leaks via `IAsyncDisposable`.

### Lifetime

| Component | DI Lifetime | Rationale |
|---|---|---|
| `NpgsqlConnectionFactory` | **Singleton** | Stateless; holds only the connection string |
| `DapperUnitOfWork` | **Scoped** | One connection + transaction per HTTP request |
| `DapperPurchaseRepository` | **Scoped** | Depends on scoped `DapperUnitOfWork` |
| `DatabaseOptions` | via `IOptions<T>` | Bound from `IConfiguration` once |

### How Repositories Access the Connection

`DapperUnitOfWork` exposes two properties: `Connection` (`NpgsqlConnection`, opened on `Begin()`) and `Transaction` (`NpgsqlTransaction?`, non-null between `Begin()` and `Commit()`/`Rollback()`).

Repositories accept `DapperUnitOfWork` **concrete type** via constructor — they do **not** depend on `IUnitOfWork`. The service layer continues to depend on `IUnitOfWork` (the abstraction). This avoids a leaky abstraction: the interface hides the connection, but Dapper repos genuinely need it.

---

## 4. Entity-to-Row Mapping Decisions

### The Core Problem

`Purchase` has private setters and a private constructor (Dapper can't set properties directly), plus `Option<string> Comment` (Dapper doesn't know about the Optional package).

### Solution: Row DTO + Manual Mapping

```
purchases table row
       ↓  (Dapper auto-maps inside SQL command)
  PurchaseRow  (flat record, nullable string for comment)
       ↓  (manual mapping in repository)
  Purchase     (domain entity, Option<string> for comment)
```

- **`PurchaseRow`** — an `internal sealed record` mirroring the database columns with plain CLR types. Lives in `SqlCommands/Purchases/`.
- **`Reconstitute`** — an `internal static` factory method on the entity that accepts primitive parameters matching the DB columns, creates the entity via the private constructor, and converts `string?` → `Option<string>`. No validation — data is trusted from the database.

### Reconstitute Strategy

| Option | Pros | Cons |
|---|---|---|
| **A. `internal static Reconstitute(...)` on entity** | Clean, no reflection | Slightly opens entity surface; mitigated by `internal` + `InternalsVisibleTo` |
| **B. `System.Reflection`** | Zero entity changes | Fragile, slower, hides coupling |

**Chosen: Option A.**

### `InternalsVisibleTo`

Add `InternalsVisibleTo` for `MyMoneyTrackingBot.Infrastructure` and `MyMoneyTrackingBot.Domain.Tests` to `Domain.csproj`.

---

## 5. SQL Command Abstraction

Each SQL operation is encapsulated in a dedicated **SQL command class** with a companion **`.sql` file**, instead of embedding SQL as `const string` fields inside repository classes.

**Benefits:** Separation of concerns (SQL in `.sql` files, C# handles binding/mapping), single responsibility, testability, discoverability (browsing `SqlCommands/` gives a complete inventory of every SQL operation).

### Why No Interfaces

SQL commands are the lowest-level infrastructure detail — internal implementation artifacts, never mocked, never swapped, never referenced outside the Infrastructure assembly. Each command is a **concrete `internal sealed` class** extending `SqlCommandBase` with a typed `Execute` method. Method signatures vary naturally per command (`IEnumerable<TRow>` vs `int`).

### `SqlCommandBase` — Shared SQL Loading

An `internal abstract` base class that:

- Holds a `Lazy<string>` field for the SQL text, exposed via a `protected string Sql` property.
- Loads the SQL from an embedded resource via `Assembly.GetManifestResourceStream()` on first access.
- Uses **convention-based naming**: resource name = `{command namespace}.{ClassName minus "SqlCommand" suffix}.sql`. A `virtual GetSqlFileName()` method allows overriding the convention if needed.
- Throws `InvalidOperationException` if the resource is not found (fail-fast).

| Aspect | Decision | Rationale |
|---|---|---|
| **Loading strategy** | `Lazy<string>` — loaded once, cached forever | SQL never changes at runtime |
| **Resource naming** | Convention-based: namespace + filename | No magic strings; override only if needed |
| **Failure mode** | `InvalidOperationException` on missing resource | Fail fast rather than silent null |

### Command Lifecycle

Commands are **stateless singletons** (only field is the cached SQL string). `DapperUnitOfWork` is passed explicitly into `Execute` rather than injected via constructor — this keeps commands shareable across scopes.

### Data Flow

```
Repository method called
       │
       │  builds parameter record (plain CLR types)
       ▼
SqlCommand.Execute(unitOfWork, parameters, ct)
       │
       │  reads cached SQL from embedded .sql file
       │  creates CommandDefinition(sql, parameters, transaction, ct)
       │  executes via Dapper (QueryAsync or ExecuteAsync)
       ▼
Raw rows (PurchaseRow / int)
       │
       │  (returned to repository)
       ▼
Repository maps rows → domain entities via Reconstitute
```

---

## 6. Purchase SQL Commands

Five SQL commands for `DapperPurchaseRepository`:

| # | Command Class | `.sql` File | Parameters | Returns | Design Notes |
|---|---|---|---|---|---|
| 1 | `InsertPurchaseSqlCommand` | `InsertPurchase.sql` | All purchase columns (Guid Id, Guid BudgetId, ..., string? Comment, ...) | `IEnumerable<PurchaseRow>` | `INSERT ... RETURNING` — uses `QueryAsync`. App generates `Id` and `CreatedAt`, not DB defaults. |
| 2 | `SelectPurchasesByMessageReferenceSqlCommand` | `SelectPurchasesByMessageReference.sql` | long TelegramChatId, long TelegramMessageId | `IEnumerable<PurchaseRow>` | `JOIN chats` to resolve Telegram chat ID → internal UUID. Uses index `ix_purchases_chat_id_telegram_message_id`. |
| 3 | `DeletePurchasesByMessageReferenceSqlCommand` | `DeletePurchasesByMessageReference.sql` | long TelegramChatId, long TelegramMessageId | `int` (affected rows) | Subquery resolves Telegram chat ID → internal UUID. Uses `ExecuteAsync`. |
| 4 | `SelectPurchasesByBudgetSqlCommand` | `SelectPurchasesByBudget.sql` | Guid BudgetId, DateTimeOffset? From, DateTimeOffset? To | `IEnumerable<PurchaseRow>` | Optional date range via `IS NULL` coalesce in WHERE — no dynamic SQL. `@To` uses `<` (exclusive). Uses index `ix_purchases_budget_id_created_at`. |
| 5 | `DeletePurchaseByIdSqlCommand` | `DeletePurchaseById.sql` | Guid Id | `int` (affected rows) | Simple `DELETE ... WHERE id = @Id`. Uses `ExecuteAsync`. |

### Shared `PurchaseRow` Record

An `internal sealed record` in `SqlCommands/Purchases/PurchaseRow.cs` mirroring the `purchases` table columns with plain CLR types (nullable `string?` for `Comment`). Shared across all purchase commands that return purchase data.

### Parameter Records

Each command has its own `internal sealed record` with plain CLR types — no `Option<T>` at the infrastructure boundary.

---

## 7. `DapperPurchaseRepository`

### Structure

- **Visibility:** `internal sealed` class implementing `IPurchaseRepository`.
- **Constructor:** Accepts `DapperUnitOfWork` (concrete) + all five SQL command singletons.
- **No raw SQL** — repository contains zero SQL strings; all SQL lives in command classes.

### Method Pattern

Each interface method follows the same delegation pattern:

1. Build a parameter record from the domain object (converting `Option<T>` → nullable via `.Match()`).
2. Call the corresponding command's `Execute(unitOfWork, parameters, ct)`.
3. Map the result: for queries, convert `PurchaseRow` → `Purchase` via a private `MapToPurchase` helper that calls `Purchase.Reconstitute(...)`. For deletes, return the affected count or convert to `bool`.

| Aspect | Decision |
|---|---|
| **Class visibility** | `internal sealed` — consumers depend on the interface |
| **No raw SQL** | All SQL lives in command classes and `.sql` files |
| **Delegation** | Each method builds a parameter record → calls command → maps result |
| **`Option<string>` → `string?`** | On write: `.Match(some: c => c, none: () => (string?)null)` |
| **`string?` → `Option<string>`** | On read: `Reconstitute` handles the conversion internally |
| **Naming** | No `Async` suffix per coding conventions |

---

## 8. `NpgsqlConnectionFactory`

**File:** `Infrastructure/Data/NpgsqlConnectionFactory.cs`

- `internal sealed` class, **singleton** lifetime.
- Accepts `IOptions<DatabaseOptions>` via constructor, extracts the connection string.
- Single method `Create()` returns a new unopened `NpgsqlConnection`.

**`DatabaseOptions`** (`Infrastructure/Data/DatabaseOptions.cs`): a `public sealed` class with `SectionName = "Database"` and a `ConnectionString` property. Bound from `appsettings.json` section `Database:ConnectionString` (or env var `Database__ConnectionString`).

---

## 9. `DapperUnitOfWork`

**File:** `Infrastructure/Data/DapperUnitOfWork.cs`

- `internal sealed` class implementing `IUnitOfWork` and `IAsyncDisposable`, **scoped** lifetime.
- Accepts `NpgsqlConnectionFactory` via constructor.
- Exposes `Connection` property (throws `InvalidOperationException` if `Begin()` not called — fail-fast) and nullable `Transaction` property.
- **`Begin()`** — creates connection via factory, opens it, begins a transaction.
- **`Commit()`** / **`Rollback()`** — commits/rolls back the transaction and disposes it; sets transaction to null.
- **`DisposeAsync()`** — cleans up both transaction and connection, covering the case where `Commit`/`Rollback` was never called (exception path).

---

## 10. DI Registration

### `AddDapperInfrastructure` Method

A new extension method alongside the existing `AddStubInfrastructure` that registers:

1. `DatabaseOptions` via `IOptions<T>` pattern (bound from configuration).
2. `NpgsqlConnectionFactory` as **singleton**.
3. `DapperUnitOfWork` with **dual registration**:
   - `AddScoped<DapperUnitOfWork>()` — repositories inject concrete type for `Connection`/`Transaction`.
   - `AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DapperUnitOfWork>())` — services inject the abstraction.
   - Both resolve to the **same scoped instance** per request.
4. All SQL command classes as **singletons** (stateless, hold only cached SQL text).
5. All repository implementations as **scoped** (depend on scoped `DapperUnitOfWork`).

### Switching from Stubs to Dapper

Update `AddInfrastructure` to call `AddDapperInfrastructure` instead of `AddStubInfrastructure`. The `AddStubInfrastructure` method is preserved for use in unit tests where no database is available.

---

## 11. Integration Tests

### Test Project

```
tests/MyMoneyTrackingBot.Infrastructure.Tests/
├── MyMoneyTrackingBot.Infrastructure.Tests.csproj
├── Fixtures/
│   └── PostgresFixture.cs
├── Repositories/
│   └── DapperPurchaseRepositoryTests.cs
└── GlobalUsings.cs
```

NuGet packages: `Testcontainers.PostgreSql`, `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `FluentAssertions`, `NSubstitute`.

### `PostgresFixture`

An `IAsyncLifetime` fixture that spins up a PostgreSQL 16 container via Testcontainers, runs all migrations via `DatabaseMigrator`, and exposes the connection string. Shared across tests via `IClassFixture<PostgresFixture>`.

### Test Cases

| # | Test Name | Scenario |
|---|---|---|
| 1 | `Create_PersistsPurchaseAndReturnsSameEntity` | Insert a purchase, verify all fields round-trip correctly |
| 2 | `Create_WithComment_PersistsCommentCorrectly` | Verify `Option<string>` comment is stored and retrieved |
| 3 | `Create_WithoutComment_ReturnsNoneForComment` | Verify `None` comment maps to `NULL` in DB and back to `None` |
| 4 | `GetByMessageReference_ExistingPurchase_ReturnsList` | Insert a purchase, query by `MessageReference`, verify found |
| 5 | `GetByMessageReference_NonExistentReference_ReturnsEmptyList` | Query with non-existent Telegram IDs, verify empty result |
| 6 | `DeleteByMessageReference_ExistingPurchase_ReturnsDeletedCount` | Insert, delete by reference, verify count = 1 |
| 7 | `DeleteByMessageReference_NonExistent_ReturnsZero` | Delete with non-existent reference, verify count = 0 |
| 8 | `GetByBudget_NoDates_ReturnsAllPurchasesDescending` | Insert multiple purchases, verify order |
| 9 | `GetByBudget_WithDateRange_FiltersCorrectly` | Insert purchases across dates, filter by range, verify subset |
| 10 | `GetByBudget_EmptyBudget_ReturnsEmptyList` | Query a budget with no purchases |
| 11 | `Delete_ExistingPurchase_ReturnsTrue` | Insert, delete by ID, verify `true` |
| 12 | `Delete_NonExistentId_ReturnsFalse` | Delete by random GUID, verify `false` |

### Test Setup Pattern

Each test:

1. Creates prerequisite rows (`users`, `chats`, `budgets`, `budget_members`, `categories`) directly via Dapper — not through the repository under test.
2. Calls the repository method under test.
3. Asserts the result using FluentAssertions.
4. Runs inside a transaction that is **rolled back** after the test to keep the database clean.

---

## 12. Checklist

### 12.1 Shared Infrastructure (once, before any repository)

- [ ] Create `Infrastructure/Data/DatabaseOptions.cs`
- [ ] Create `Infrastructure/Data/NpgsqlConnectionFactory.cs`
- [ ] Create `Infrastructure/Data/DapperUnitOfWork.cs`
- [ ] Create `Infrastructure/SqlCommands/SqlCommandBase.cs`
- [ ] Add `<EmbeddedResource Include="SqlCommands\**\*.sql" />` to `Infrastructure.csproj`
- [ ] Add `InternalsVisibleTo` for `MyMoneyTrackingBot.Infrastructure` and `MyMoneyTrackingBot.Domain.Tests` to `Domain.csproj`
- [ ] Add `AddDapperInfrastructure` method to `Infrastructure/DependencyInjection.cs`
- [ ] Update `AddInfrastructure` to call `AddDapperInfrastructure` instead of `AddStubInfrastructure`
- [ ] Verify `appsettings.json` has a `Database:ConnectionString` key
- [ ] Create `tests/MyMoneyTrackingBot.Infrastructure.Tests/` project with Testcontainers
- [ ] Create `PostgresFixture` with container lifecycle and migration execution
- [ ] Update CI workflow to run infrastructure tests in a separate job (requires Docker)

### 12.2 Per Repository (repeat for each `Dapper{Entity}Repository`)

- [ ] Add `internal static Reconstitute(...)` method to `Domain/Entities/{Entity}.cs`
- [ ] Create `Infrastructure/SqlCommands/{Entities}/{Entity}Row.cs` (shared row DTO)
- [ ] For each `I{Entity}Repository` interface method:
  - [ ] Create `{Operation}{Entity}.sql` file with the SQL query
  - [ ] Create `{Operation}{Entity}SqlCommand.cs` with parameter record and `Execute` method
- [ ] Create `Infrastructure/Repositories/Dapper{Entity}Repository.cs` with:
  - Constructor accepting all SQL commands + `DapperUnitOfWork`
  - All interface methods (delegating to commands)
  - Private `MapTo{Entity}` helper
- [ ] Register SQL commands as singletons and repository as scoped in `AddDapperInfrastructure`
- [ ] Write integration tests in `Infrastructure.Tests/Repositories/Dapper{Entity}RepositoryTests.cs`
- [ ] Run `dotnet test` and verify all tests pass

---

## 13. Patterns to Replicate for Other Repositories

| Repository | Reconstitute Needed? | Option<T> Fields | Join Required? | Special SQL |
|---|---|---|---|---|
| `DapperUserRepository` | Yes | `TelegramUsername`, `PersonalChatId` | No | `INSERT ... ON CONFLICT (telegram_user_id) DO UPDATE` for upsert |
| `DapperChatRepository` | Yes | `Title` | No | `INSERT ... ON CONFLICT (telegram_chat_id) DO UPDATE` for upsert; `UPDATE chats SET active_budget_id` for `SetActiveBudget` |
| `DapperBudgetRepository` | Yes | None | Yes (join `chats` for `GetActiveBudgetForChat`; join `budget_members` for `GetPersonalBudgetForUser`) | `IsMember` returns `bool` via `SELECT EXISTS(...)` |
| `DapperCategoryRepository` | Yes | `BudgetId` | No | `keywords` column is `JSONB` — read as `string` in row DTO, deserialize in repository mapping |
| `DapperPurchaseRepository` | Yes | `Comment` | Yes (join `chats` for `GetByMessageReference`) | Bulk delete by message reference |

### Common Patterns

1. **Constructor** accepts `DapperUnitOfWork` (concrete type) + all SQL command singletons.
2. **No raw SQL in repositories** — all SQL lives in `.sql` embedded resource files, loaded by command classes.
3. **SQL command per operation** — concrete `internal sealed` class extending `SqlCommandBase`, registered as **singleton**. No interfaces.
4. **Row DTO** — `internal sealed record` shared across commands in `SqlCommands/{Entity}/`.
5. **Parameter record** per command — `internal sealed record` with plain CLR types, no `Option<T>`.
6. **`Reconstitute`** factory on the entity converts row → domain object.
7. **`CommandDefinition`** used inside command classes for all Dapper calls to forward `CancellationToken`.
8. **`Option<T>` ↔ nullable** conversion happens in the repository (parameter building and result mapping).
9. **`internal sealed`** visibility — both commands and repositories are invisible outside Infrastructure.
10. **Lifetime separation** — commands are singletons (stateless); repositories are scoped.

### SQL Command Folder Structure

```
SqlCommands/
├── SqlCommandBase.cs
├── Purchases/
│   ├── PurchaseRow.cs
│   ├── InsertPurchaseSqlCommand.cs
│   ├── InsertPurchase.sql
│   └── ...
├── Users/
│   ├── UserRow.cs
│   ├── UpsertUserSqlCommand.cs
│   ├── UpsertUser.sql
│   └── ...
├── Chats/
│   ├── ChatRow.cs
│   └── ...
├── Budgets/
│   ├── BudgetRow.cs
│   ├── BudgetMemberRow.cs
│   └── ...
└── Categories/
    ├── CategoryRow.cs
    └── ...
```

### JSONB Handling for `DapperCategoryRepository`

The `categories.keywords` column is `JSONB`. Read as `string` in the `CategoryRow` record and deserialize in the repository's mapping function — simpler than a global Dapper type handler.

### Upsert Pattern for `DapperUserRepository` / `DapperChatRepository`

Use PostgreSQL's `INSERT ... ON CONFLICT ... DO UPDATE SET ... RETURNING ...`. Use `COALESCE(EXCLUDED.x, table.x)` to ensure incoming `NULL` does not overwrite an existing non-`NULL` value.
