# Architecture Review — Clean Architecture Compliance

**Date:** 2026-03-21
**Scope:** Full codebase review — layer isolation, abstraction placement, dependency rule, coding conventions

---

## 1 — Executive Summary

The project follows Clean Architecture principles **well overall**. The dependency rule is strictly respected at the project-reference level, the Bot is fully decoupled via HTTP, and abstractions are generally placed in the correct layers. The main areas for improvement are: coding convention inconsistencies between layers, missing transactional safety in one service method, unnecessary framework coupling in Infrastructure, and several pieces of dead code in Domain.

---

## 2 — Dependency Rule Compliance

### 2.1 Project References

| Project | References | Verdict |
|---|---|---|
| **Domain** | *(none)* | ✅ Pure — no project dependencies |
| **Application** | Domain | ✅ Correct — depends on inner layer only |
| **Infrastructure** | Application, Domain | ✅ Correct — implements ports from both |
| **Api** | Infrastructure, Application | ✅ Correct — composition root |
| **Bot** | *(none)* | ✅ Fully decoupled — HTTP-only client |

The one-way dependency rule is **strictly enforced**. No reverse or lateral references exist.

### 2.2 Test Projects

| Test Project | References | Verdict |
|---|---|---|
| Domain.Tests | Domain | ✅ |
| Application.Tests | Application (+ Domain transitively) | ✅ |
| Bot.Tests | Bot | ✅ |

Test projects only reference the layer they test. No test imports types from layers other than the one under test and its immediate inward dependency.

---

## 3 — Abstraction Placement

### 3.1 Correctly Placed

| Abstraction | Location | Rationale |
|---|---|---|
| `IUserRepository`, `IChatRepository`, `IPurchaseRepository`, `ICategoryRepository`, `IBudgetRepository` | Domain | Domain ports — implemented in Infrastructure ✅ |
| `IUserService`, `IPurchaseService`, `IBudgetService` | Application | Application ports — consumed by Api ✅ |
| `IPurchaseCategorizationService` | Application | Application port — implemented in Infrastructure ✅ |
| `IUnitOfWork` | Application | Cross-cutting concern owned by Application ✅ |

### 3.2 Observations

- **`IApiClient` in Bot** — Correctly placed. Bot defines its own HTTP client contract without importing any internal types.
- **No shared contract library** — Bot and Api each define their own request/response DTOs independently. This is **correct by design** (Bot knows nothing about the backend's internal types) but creates maintenance overhead. If DTOs drift apart, runtime errors will only surface at integration time. Consider a `MyMoneyTrackingBot.Contracts` NuGet/project for shared HTTP models, or add contract tests.

---

## 4 — Issues Found

### 4.1 HIGH — Coding Conventions: Private Field Naming Inconsistency

**Convention:** *"Do not use underscores for private fields; use camelCase without prefixes."*
**Convention:** *"Always use prefix `this` when accessing instance members."*

Application services violate both rules:

```csharp
// ❌ Application/Services/BudgetService.cs — underscores, no this.
private readonly IUserRepository _userRepository;
...
var userOption = await _userRepository.GetByTelegramUserId(...);
```

Infrastructure follows both conventions correctly:

```csharp
// ✅ Infrastructure/Repositories/DapperBudgetRepository.cs
private readonly DapperUnitOfWork unitOfWork;
...
var row = await this.selectById.Execute(...);
```

**Affected files:**
- `Application/Services/BudgetService.cs`
- `Application/Services/PurchaseService.cs`
- `Application/Services/UserService.cs`

**Recommendation:** Rename all `_fieldName` to `fieldName` and add `this.` prefix in Application services to match Infrastructure conventions and the documented coding standard.

---

### 4.2 HIGH — Missing Transaction in `PurchaseService.DeletePurchaseByMessage`

All other service methods correctly wrap operations in `Begin`/`Commit`/`Rollback`. `DeletePurchaseByMessage` performs four repository calls **without a transaction**:

```csharp
// PurchaseService.cs — no Begin/Commit/Rollback wrapping
var requestingUser = await _userRepository.GetByTelegramUserId(...);
var purchases = await _purchaseRepository.GetByMessageReference(...);
var isMember = await _budgetRepository.IsMember(...);
return await _purchaseRepository.DeleteByMessageReference(...);
```

Under concurrent access, the authorization check (`IsMember`) could pass on stale data. The delete could also race with another deletion.

**Recommendation:** Wrap `DeletePurchaseByMessage` in the same `IUnitOfWork` Begin/Commit/Rollback pattern used by all other service methods.

---

### 4.3 HIGH — `Serilog.AspNetCore` in Infrastructure Project

`Infrastructure.csproj` depends on `Serilog.AspNetCore` (v10.0.0). Infrastructure is a plain class library, not an ASP.NET Core host. This package:
- Pulls in ASP.NET Core framework dependencies into a layer that should be framework-agnostic
- Is not directly used in any Infrastructure code — `DatabaseMigrator` uses `ILogger<T>` from `Microsoft.Extensions.Logging`
- Belongs exclusively in hosting projects (Api, Bot)

**Recommendation:** Remove the `Serilog.AspNetCore` PackageReference from `Infrastructure.csproj`. If logging abstractions are needed, depend on `Microsoft.Extensions.Logging.Abstractions` instead.

---

### 4.4 MEDIUM — Domain Events: Declared but Never Raised

Three domain events exist as records but are completely inert:
- `PurchaseCreatedEvent`
- `PurchaseDeletedEvent`
- `BudgetMemberAddedEvent`

There is no event collection mechanism on entities, no `IDomainEventDispatcher`, and no event handlers anywhere in the codebase. These are dead code.

**Recommendation:** Either remove the events until they are needed (YAGNI), or implement a minimal dispatch mechanism if event-driven behavior is planned for the near term.

---

### 4.5 MEDIUM — `Money` Value Object Unused

`Domain/ValueObjects/Money.cs` is defined with `Amount + Currency` but is never referenced by any entity, service, or repository. Purchases store `Amount` as a raw `decimal`; currency comes from the owning `Budget`.

**Recommendation:** Remove `Money` until it serves a concrete purpose, or integrate it into `Purchase` if stronger typing of monetary amounts is desired.

---

### 4.6 MEDIUM — `Chat` Entity Missing `ActiveBudgetId`

The database schema and `ChatRow` include `active_budget_id`, but the Domain `Chat` entity does not expose this property. `Chat.Reconstitute()` ignores it:

```csharp
// Domain — no ActiveBudgetId
public sealed class Chat { Guid Id; long TelegramChatId; bool IsGroup; Option<string> Title; }

// Infrastructure — has it
internal sealed record ChatRow(Guid Id, long TelegramChatId, bool IsGroup, string? Title, Guid? ActiveBudgetId);
```

The active budget relationship is only accessible through `IBudgetRepository.GetActiveBudgetForChat`. While this works, it means the `Chat` entity is an incomplete representation of its database row — a partial mapping that bypasses the aggregate.

**Recommendation:** Add `Option<Guid> ActiveBudgetId` to the `Chat` entity and its `Reconstitute` method so the entity faithfully reflects the persisted state.

---

### 4.7 MEDIUM — Unit of Work Boilerplate

Every service method repeats the same transactional pattern:

```csharp
await _unitOfWork.Begin(ct);
try
{
    // ... business logic ...
    await _unitOfWork.Commit(ct);
    return result;
}
catch
{
    await _unitOfWork.Rollback(ct);
    throw;
}
```

This creates ~8 lines of ceremony per method, and forgetting the pattern (as in 4.2) causes bugs.

**Recommendation:** Consider a helper method or middleware that wraps the transaction lifecycle:

```csharp
// Example: IUnitOfWork extension
public static async Task<T> Execute<T>(
    this IUnitOfWork uow,
    Func<Task<T>> operation,
    CancellationToken ct)
{
    await uow.Begin(ct);
    try { var result = await operation(); await uow.Commit(ct); return result; }
    catch { await uow.Rollback(ct); throw; }
}
```

---

### 4.8 MEDIUM — No Infrastructure Integration Tests

Test coverage exists for Domain (entity/value object behavior), Application (service logic with mocked repos), and Bot (handler + parser). There are **no tests for Infrastructure** — meaning:
- SQL commands are untested against a real database
- Dapper mappings (`Reconstitute`, `MapTo*`) are verified only through Application tests hitting stubs
- `DapperUnitOfWork` transaction behavior is untested
- `DatabaseMigrator` is untested

**Recommendation:** Add an `MyMoneyTrackingBot.Infrastructure.Tests` project with integration tests using Testcontainers (PostgreSQL) to verify repository implementations against real SQL.

---

### 4.9 MEDIUM — Stub Implementations in Production Assembly

`Infrastructure/Stubs/StubInfrastructure.cs` contains ~150 lines of in-memory test doubles:
- `StubDataStore`, `StubUnitOfWork`, `StubUserRepository`, `StubChatRepository`, `StubBudgetRepository`, `StubPurchaseRepository`, `StubCategoryRepository`, `StubPurchaseCategorizationService`

These are registered via `AddStubInfrastructure()` for development without a database. While pragmatic, shipping test doubles in production code:
- Increases assembly size
- Risks accidental use in production
- Blurs the boundary between test and production code

**Recommendation:** Move stubs to a separate `MyMoneyTrackingBot.Infrastructure.Stubs` project or guard `AddStubInfrastructure()` with `#if DEBUG` / a build constant.

---

### 4.10 LOW — `FluentValidation.AspNetCore` Is Deprecated

`Api.csproj` references `FluentValidation.AspNetCore` (v11.3.0). This package has been deprecated by its maintainer in favor of manual registration with `FluentValidation.DependencyInjectionExtensions`.

**Recommendation:** Replace with `FluentValidation.DependencyInjectionExtensions` and register validators manually:
```csharp
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
```
Note: the registration call itself is the same — only the package reference changes.

---

### 4.11 LOW — `Option<T>` at the Application–Api Boundary

Application DTOs (`PurchaseDto`, `UserDto`, `BudgetSummaryDto`) use `Option<T>` from the `Optional` package. This forces the Api layer to understand and call `.Match()` on every optional field when constructing responses.

This is not a rule violation — the Api layer is allowed to depend on Application, and `Option<T>` is part of that contract. But it does mean the `Optional` package semantics leak all the way to the composition root.

**Recommendation:** No action required if the team is committed to `Option<T>` across the stack. If the boundary becomes a pain point, consider using nullable types in Application DTOs and reserving `Option<T>` for Domain entities only.

---

### 4.12 LOW — Repositories Depend on Concrete `DapperUnitOfWork`

All Dapper repositories take `DapperUnitOfWork` (a concrete class) via constructor injection, not an abstraction:

```csharp
internal sealed class DapperBudgetRepository : IBudgetRepository
{
    private readonly DapperUnitOfWork unitOfWork;
    ...
}
```

Since both the repositories and `DapperUnitOfWork` live inside Infrastructure, this is **acceptable** — they are implementation details of the same layer. However, it prevents unit-testing repositories with a different connection source.

**Recommendation:** No immediate action needed. If repository-level unit testing becomes a goal, extract an `IDbConnectionProvider` abstraction exposing `Connection` and `Transaction`.

---

## 5 — What's Done Well

| Area | Observation |
|---|---|
| **Project-level dependency rule** | Strictly enforced — no violations |
| **Bot isolation** | Zero internal project references; communicates only via HTTP |
| **Entity encapsulation** | Private constructors + static factory methods + `internal Reconstitute` — prevents invalid state |
| **`InternalsVisibleTo`** | Used precisely: Domain → Infrastructure (for `Reconstitute`), Domain → Domain.Tests, Application → Application.Tests |
| **SqlCommand pattern** | Embedded SQL files + `SqlCommandBase` + typed `Parameters` records = clean, consistent data access |
| **Immutable Row records** | Infrastructure DTOs are sealed records, cleanly separated from Domain entities |
| **Validation at boundary** | `FluentValidation` + `ValidationFilter<T>` ensures all input is validated before entering the Application layer |
| **Exception-to-HTTP mapping** | `GlobalExceptionHandler` centralizes Application exceptions → HTTP status codes |
| **Composition root clarity** | `Api/Program.cs` is a clean composition root: `AddApplication()` + `AddInfrastructure()` + middleware |
| **Consistent `Option<T>` use** | Domain entities use `Option<T>` for nullable fields; API responses map to nullable — clear boundary |
| **Test structure** | AAA pattern, NSubstitute, FluentAssertions — consistent across all test projects |

---

## 6 — Summary of Recommendations

| # | Severity | Issue | Action |
|---|---|---|---|
| 4.1 | HIGH | Private field naming + missing `this.` in Application | Rename fields, add `this.` prefix |
| 4.2 | HIGH | `DeletePurchaseByMessage` missing transaction | Wrap in `IUnitOfWork` Begin/Commit/Rollback |
| 4.3 | HIGH | `Serilog.AspNetCore` in Infrastructure | Remove; use `Microsoft.Extensions.Logging.Abstractions` if needed |
| 4.4 | MEDIUM | Domain events never raised | Remove or implement dispatch mechanism |
| 4.5 | MEDIUM | `Money` value object unused | Remove until needed |
| 4.6 | MEDIUM | `Chat` entity missing `ActiveBudgetId` | Add `Option<Guid> ActiveBudgetId` to entity |
| 4.7 | MEDIUM | UoW boilerplate in every service | Extract transaction helper method |
| 4.8 | MEDIUM | No Infrastructure integration tests | Add test project with Testcontainers |
| 4.9 | MEDIUM | Stubs in production assembly | Move to separate project or guard with `#if DEBUG` |
| 4.10 | LOW | `FluentValidation.AspNetCore` deprecated | Replace with `FluentValidation.DependencyInjectionExtensions` |
| 4.11 | LOW | `Option<T>` leaking to Api boundary | Monitor; consider nullable DTOs if problematic |
| 4.12 | LOW | Repos depend on concrete `DapperUnitOfWork` | Acceptable; extract abstraction if repo testing needed |
