# Currency Conversion — Feature Implementation Plan

## Overview

Allow users to record purchases in their own currency, with automatic conversion to the budget's base currency at record time.

**Currency resolution order:** message currency → user default currency → budget currency (no conversion)

**Confirmation when converted:** `✅ 500.00 RUB (5.50 EUR) — groceries (Food)`

**Exchange rates:** fetched from OpenExchangeRates API, cached in DB for 12 h. USD-based rates stored; cross-rates derived as `amount × (rate[to] / rate[from])`.

---

## Phase 1 — Database Migrations

- [ ] `005_add_default_currency_to_users.sql` — `ALTER TABLE users ADD COLUMN default_currency CHAR(3) NULL`
- [ ] `006_add_original_fields_to_purchases.sql` — add `original_amount NUMERIC(18,2) NULL`, `original_currency CHAR(3) NULL` to `purchases`
- [ ] `007_create_exchange_rate_cache.sql` — create table `exchange_rate_cache(currency CHAR(3) PK, usd_rate NUMERIC(18,8) NOT NULL, fetched_at TIMESTAMPTZ NOT NULL)`

---

## Phase 2 — Domain Layer

- [ ] `User.cs` — add `Option<string> DefaultCurrency { get; private set; }`; update `Create()`, `Reconstitute()`; add `SetDefaultCurrency(string currency)` method (validates 3-char uppercase)
- [ ] `Purchase.cs` — add `Option<decimal> OriginalAmount` and `Option<string> OriginalCurrency`; update `Create()` and `Reconstitute()` with these parameters
- [ ] `IUserRepository.cs` — add `Task SetDefaultCurrency(long telegramUserId, string currency, CancellationToken ct = default)`
- [ ] `IExchangeRateCacheRepository.cs` (new) — define `ExchangeRateCacheEntry` record and interface with `GetAll` / `UpsertAll` methods

---

## Phase 3 — Application Layer

- [ ] `ICurrencyConverter.cs` (new, in `Application/Abstractions/`) — `Task<decimal> Convert(decimal amount, string fromCurrency, string toCurrency, CancellationToken ct)`
- [ ] `UnsupportedCurrencyException.cs` (new, in `Application/Exceptions/`) — thrown when a currency code is absent from the rate cache
- [ ] `UserDto.cs` — add `Option<string> DefaultCurrency`
- [ ] `PurchaseDto.cs` — add `Option<decimal> OriginalAmount`, `Option<string> OriginalCurrency`
- [ ] `UserService.cs` — add `SetDefaultCurrency(long telegramUserId, string currency, CancellationToken ct)` calling `IUserRepository.SetDefaultCurrency`
- [ ] `PurchaseService.cs` — inject `ICurrencyConverter`; add `Option<string> currency` parameter to `RecordPurchase`; implement resolution logic and conditional conversion; pass original fields through to `Purchase.Create` and returned `PurchaseDto`

---

## Phase 4 — Infrastructure

### SQL — Users
- [ ] `UserRow.cs` — add `string? DefaultCurrency`
- [ ] `UpsertUser.sql` — add `default_currency` to `RETURNING` clause only (do not overwrite in the `SET` list)
- [ ] `UpdateUserDefaultCurrency/` (new folder) — `UpdateUserDefaultCurrency.sql` (`UPDATE users SET default_currency = @DefaultCurrency WHERE telegram_user_id = @TelegramUserId RETURNING …`) + `UpdateUserDefaultCurrencySqlCommand.cs`

### SQL — Purchases
- [ ] `PurchaseRow.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency`
- [ ] `InsertPurchase.sql` — add `original_amount`, `original_currency` to INSERT columns and RETURNING
- [ ] `InsertPurchaseSqlCommand.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency` to `Parameters`
- [ ] All SELECT purchase SQL files — add `original_amount AS OriginalAmount`, `original_currency AS OriginalCurrency`

### SQL — Exchange Rate Cache
- [ ] `SqlCommands/ExchangeRateCache/ExchangeRateCacheRow.cs` (new)
- [ ] `SelectAllExchangeRates/SelectAllExchangeRates.sql` + `SelectAllExchangeRatesSqlCommand.cs` (new)
- [ ] `UpsertExchangeRates/UpsertExchangeRates.sql` (`INSERT … ON CONFLICT (currency) DO UPDATE SET …`) + `UpsertExchangeRatesSqlCommand.cs` (new)

### Repositories
- [ ] `DapperUserRepository.cs` — update `MapToUser()` to read `defaultCurrency`; implement `SetDefaultCurrency` using `UpdateUserDefaultCurrencySqlCommand`
- [ ] `DapperExchangeRateCacheRepository.cs` (new) — implements `IExchangeRateCacheRepository`

### Exchange Rate Converter
- [ ] Add `OpenExchangeRates.NET` NuGet package
- [ ] `ExchangeRates/OpenExchangeRatesCurrencyConverter.cs` (new) — implements `ICurrencyConverter`:
  - Same currency shortcut (return `amount` immediately)
  - Load cache; if stale (> 12 h) or empty, fetch from API and `UpsertAll`
  - On API failure with non-empty cache, log warning and use stale data
  - Throw `UnsupportedCurrencyException` if either currency is missing from cache
  - Return `amount × (rates[to] / rates[from])`
- [ ] `appsettings.json` — add `"OpenExchangeRates": { "AppId": "" }` section

### DI
- [ ] `DependencyInjection.cs` — register `OpenExchangeRatesClient` (singleton), `DapperExchangeRateCacheRepository` (scoped), `OpenExchangeRatesCurrencyConverter` as `ICurrencyConverter` (scoped), new SQL command singletons

---

## Phase 5 — API Layer

- [ ] `RecordPurchaseRequest.cs` — add `string? Currency`
- [ ] `SetUserDefaultCurrencyRequest.cs` (new) — `string Currency`
- [ ] `PurchaseResponse.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency`; update `From(PurchaseDto)` factory
- [ ] `UserEndpoints.cs` — add `PUT /users/{telegramUserId}/default-currency` → `IUserService.SetDefaultCurrency`; returns `204 NoContent`; `.ProducesProblem(404)` + `.ProducesProblem(422)`
- [ ] `GlobalExceptionHandler.cs` — add `UnsupportedCurrencyException → 422 UnprocessableEntity`

---

## Phase 6 — Bot Layer

- [ ] `ParsedPurchaseLine.cs` — add `Option<string> Currency`
- [ ] `RegexMessageParser.cs` — after parsing the amount token, check if the next token matches `^[A-Z]{3}$`; if so, treat it as currency and the remainder as the label; otherwise the full post-amount text is the label
- [ ] `UpdateHandler.PurchaseCommand.cs` — pass `currency` to `RecordPurchaseRequest`; update `BuildConfirmationLine` to show `✅ 500.00 RUB (5.50 EUR) — groceries (Food)[ · comment]` when original fields are present
- [ ] `UpdateHandler.SetCurrencyCommand.cs` (new partial file) — `/setcurrency RUB` command; calls `PUT /users/{telegramUserId}/default-currency`; replies with success, usage error, or unsupported-currency error
- [ ] `UpdateHandler.cs` — add `/setcurrency` branch in `Handle()` dispatch

---

## Phase 7 — Stubs

- [ ] `StubUserRepository` — update `Upsert` to preserve existing `DefaultCurrency`; add `SetDefaultCurrency` implementation
- [ ] `StubCurrencyConverter` (new class) — configurable rate dictionary for tests; returns input unchanged for same currency; throws `UnsupportedCurrencyException` for explicit unsupported codes
- [ ] `StubExchangeRateCacheRepository` (new class) — in-memory `IExchangeRateCacheRepository`

---

## Phase 8 — Tests

- [ ] `PurchaseServiceTests.cs` — add cases:
  - No currency, no user default → stored in budget currency, no original fields
  - Message currency == budget currency → no conversion, no original fields
  - Message currency ≠ budget currency → `Convert` called, original fields set
  - No message currency, user default ≠ budget currency → user default triggers conversion
  - Unsupported currency → `UnsupportedCurrencyException` propagated
- [ ] `UserServiceTests.cs` — add cases:
  - `SetDefaultCurrency` happy path → `DefaultCurrency` updated in returned DTO
  - `SetDefaultCurrency` with invalid code → validation exception

---

## Phase 9 — Documentation

- [ ] `docs/DATABASE_SCHEMA.md` — add `default_currency` to users; `original_amount`/`original_currency` to purchases; `exchange_rate_cache` table; migrations 005–007
- [ ] `docs/BOT_COMMANDS.md` — add `/setcurrency`; update purchase message format and confirmation reply examples
- [ ] `docs/openapi.yaml` — add `currency` to record purchase request; `originalAmount`/`originalCurrency` to `PurchaseDto`; `defaultCurrency` to `UserDto`; `PUT /users/{telegramUserId}/default-currency`
- [ ] `docs/ADR.md` — document: currency resolution order; USD-based rate cache with cross-rate derivation; stale cache fallback strategy
