# Currency Conversion — Feature Implementation Plan

## Overview

Allow users to record purchases in their own currency, with automatic conversion to the budget's base currency at record time.

**Currency resolution order:** message currency → user default currency → budget currency (no conversion)

**Confirmation when converted:** `✅ 500.00 RUB (5.50 EUR) — groceries (Food)`

**Exchange rates:** fetched from Exchange Rate API on demand per currency pair, cached in DB for 12 h.
EUR is the base currency. Cache stores rows of `(base_currency, target_currency, rate)` where `rate` = how many target per 1 base.
Cross-rate formula: `amount × (rate[EUR→to] / rate[EUR→from])`. Special case: if either side is EUR, its rate is 1.0 (no lookup needed).

---

## Phase 1 — Database Migrations

- [x] `005_add_default_currency_to_users.sql` — `ALTER TABLE users ADD COLUMN default_currency CHAR(3) NULL`
- [x] `006_add_original_fields_to_purchases.sql` — add `original_amount NUMERIC(18,2) NULL`, `original_currency CHAR(3) NULL` to `purchases`
- [x] `007_create_exchange_rate_cache.sql`:
  ```sql
  CREATE TABLE exchange_rate_cache (
      base_currency   CHAR(3)        NOT NULL,
      target_currency CHAR(3)        NOT NULL,
      rate            NUMERIC(18, 8) NOT NULL,
      fetched_at      TIMESTAMPTZ    NOT NULL,
      PRIMARY KEY (base_currency, target_currency)
  );
  ```
  In practice `base_currency` is always `EUR`; the composite PK is kept general for correctness.

---

## Phase 2 — Domain Layer

- [x] `User.cs` — add `Option<string> DefaultCurrency { get; private set; }`; update `Create()`, `Reconstitute()`; add `SetDefaultCurrency(string currency)` method (validates 3-char uppercase)
- [x] `Purchase.cs` — add `Option<decimal> OriginalAmount` and `Option<string> OriginalCurrency`; update `Create()` and `Reconstitute()` with these parameters
- [x] `IUserRepository.cs` — add `Task SetDefaultCurrency(long telegramUserId, string currency, CancellationToken ct = default)`
- [x] `IExchangeRateCacheRepository.cs` (new):
  ```csharp
  public sealed record ExchangeRateCacheEntry(
      string BaseCurrency,
      string TargetCurrency,
      decimal Rate,
      DateTimeOffset FetchedAt);

  public interface IExchangeRateCacheRepository
  {
      Task<ExchangeRateCacheEntry?> GetRate(
          string baseCurrency,
          string targetCurrency,
          CancellationToken ct = default);

      Task Upsert(ExchangeRateCacheEntry entry, CancellationToken ct = default);
  }
  ```

---

## Phase 3 — Application Layer

- [x] `ICurrencyConverter.cs` (new, in `Application/Abstractions/`) — `Task<decimal> Convert(decimal amount, string fromCurrency, string toCurrency, CancellationToken ct)`
- [x] `UnsupportedCurrencyException.cs` (new, in `Application/Exceptions/`) — thrown when a currency code cannot be resolved from the API
- [x] `UserDto.cs` — add `Option<string> DefaultCurrency`
- [x] `PurchaseDto.cs` — add `Option<decimal> OriginalAmount`, `Option<string> OriginalCurrency`
- [x] `UserService.cs` — add `SetDefaultCurrency(long telegramUserId, string currency, CancellationToken ct)` calling `IUserRepository.SetDefaultCurrency`; returns updated `UserDto`
- [x] `PurchaseService.cs` — inject `ICurrencyConverter`; add `Option<string> currency` parameter to `RecordPurchase`; implement resolution logic and conditional conversion; pass original fields through to `Purchase.Create` and returned `PurchaseDto`

---

## Phase 4 — Infrastructure

### SQL — Users
- [x] `UserRow.cs` — add `string? DefaultCurrency`
- [x] `UpsertUser.sql` — add `default_currency` to `RETURNING` clause only (do **not** overwrite it in the `SET` list so existing preferences are preserved)
- [x] `UpdateUserDefaultCurrency/` (new folder):
  - `UpdateUserDefaultCurrency.sql` — `UPDATE users SET default_currency = @DefaultCurrency WHERE telegram_user_id = @TelegramUserId`
  - `UpdateUserDefaultCurrencySqlCommand.cs` — `Parameters(long TelegramUserId, string DefaultCurrency)` → `Task`

### SQL — Purchases
- [x] `PurchaseRow.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency`
- [x] `InsertPurchase.sql` — add `original_amount`, `original_currency` to INSERT columns and RETURNING
- [x] `InsertPurchaseSqlCommand.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency` to `Parameters`
- [x] All SELECT purchase SQL files — add `original_amount AS OriginalAmount`, `original_currency AS OriginalCurrency`

### SQL — Exchange Rate Cache (new folder `SqlCommands/ExchangeRateCache/`)
- [x] `ExchangeRateCacheRow.cs` (new) — `internal sealed record ExchangeRateCacheRow(string BaseCurrency, string TargetCurrency, decimal Rate, DateTimeOffset FetchedAt)`
- [x] `SelectExchangeRate/SelectExchangeRate.sql` + `SelectExchangeRateSqlCommand.cs` (new) — `SELECT … WHERE base_currency = @BaseCurrency AND target_currency = @TargetCurrency`
- [x] `UpsertExchangeRate/UpsertExchangeRate.sql` + `UpsertExchangeRateSqlCommand.cs` (new) — `INSERT … ON CONFLICT (base_currency, target_currency) DO UPDATE SET rate = EXCLUDED.rate, fetched_at = EXCLUDED.fetched_at`

### Repositories
- [x] `DapperUserRepository.cs` — update `MapToUser()` to read `defaultCurrency`; implement `SetDefaultCurrency` using `UpdateUserDefaultCurrencySqlCommand`
- [x] `DapperPurchaseRepository.cs` — update `Create()` and `MapToPurchase()` with original fields
- [x] `DapperExchangeRateCacheRepository.cs` (new) — implements `IExchangeRateCacheRepository` using `SelectExchangeRateSqlCommand` and `UpsertExchangeRateSqlCommand`

### Exchange Rate Converter
- [x] Add `Microsoft.Extensions.Http` NuGet package (for `IHttpClientFactory`)
- [x] `ExchangeRates/ExchangeRateApiCurrencyConverter.cs` (new) — implements `ICurrencyConverter` using `HttpClient` + `IExchangeRateCacheRepository`
- [x] `appsettings.json` — add `"ExchangeRateApi": { "ApiKey": "" }` section

### DI
- [x] `DependencyInjection.cs` — register `IHttpClientFactory` (via `AddHttpClient`), `DapperExchangeRateCacheRepository` (scoped), `ExchangeRateApiCurrencyConverter` as `ICurrencyConverter` (scoped), new SQL command singletons

---

## Phase 5 — API Layer

- [x] `RecordPurchaseRequest.cs` — add `string? Currency`
- [x] `SetUserDefaultCurrencyRequest.cs` (new) — `string Currency`
- [x] `PurchaseResponse.cs` — add `decimal? OriginalAmount`, `string? OriginalCurrency`; update `From(PurchaseDto)` factory
- [x] `UserEndpoints.cs` — add `PUT /users/{telegramUserId}/default-currency` → `IUserService.SetDefaultCurrency`; returns `204 NoContent`; `.ProducesProblem(404)` + `.ProducesProblem(422)`
- [x] `GlobalExceptionHandler.cs` — add `UnsupportedCurrencyException → 422 UnprocessableEntity`

---

## Phase 6 — Bot Layer

- [x] `ParsedPurchaseLine.cs` — add `Option<string> Currency`
- [x] `RegexMessageParser.cs` — after parsing the amount token, check if the next whitespace-delimited token matches `^[A-Z]{3}$`; if so, treat it as currency and the remainder as the label; otherwise the full post-amount text is the label
- [x] `UpdateHandler.PurchaseCommand.cs` — pass `currency` to `RecordPurchaseRequest`; update `BuildConfirmationLine` to show `✅ 500.00 RUB (5.50 EUR) — groceries (Food)[ · comment]` when original fields are present
- [x] `UpdateHandler.SetCurrencyCommand.cs` (new partial file) — `/setcurrency RUB` command; calls `PUT /users/{telegramUserId}/default-currency`; replies with success, usage error, or unsupported-currency error
- [x] `UpdateHandler.cs` — add `/setcurrency` branch in `Handle()` dispatch

---

## Phase 7 — Stubs

- [ ] `StubUserRepository` — update `Upsert` to preserve existing `DefaultCurrency`; add `SetDefaultCurrency` implementation
- [ ] `StubCurrencyConverter` (new class) — configurable rate dictionary for tests; returns `amount` unchanged for same currency; throws `UnsupportedCurrencyException` for explicitly unsupported codes
- [ ] `StubExchangeRateCacheRepository` (new class) — in-memory `IExchangeRateCacheRepository` backed by a dictionary keyed on `(BaseCurrency, TargetCurrency)`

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
- [ ] `docs/CONFIGURATION.md` — add `ExchangeRateApi` section with `ApiKey` description
- [ ] `docs/openapi.yaml` — add `currency` to record purchase request; `originalAmount`/`originalCurrency` to `PurchaseDto`; `defaultCurrency` to `UserDto`; `PUT /users/{telegramUserId}/default-currency`
- [ ] `docs/ADR.md` — document: currency resolution order; EUR-based on-demand rate cache; cross-rate derivation formula; stale cache fallback strategy

## Phase 10 — Update Deployment Configuration

- [ ] Add missing configuration values to docker composes and sh scripts
- [ ] Print instructions for setting new configuration values in github actions
- [ ] Update github actions to include new configuration values in production deployment steps (e.g. via secrets)