# MyMoneyTrackingBot — Database Schema

**Database:** PostgreSQL 16  
**Driver:** Npgsql  
**Migrations:** DbUp — scripts applied at startup from `src/MyMoneyTrackingBot.Infrastructure/Migrations/`

---

## Table of Contents

1. [Entity Relationship Overview](#entity-relationship-overview)
2. [Tables](#tables)
   - [users](#users)
   - [chats](#chats)
   - [budgets](#budgets)
   - [budget_members](#budget_members)
   - [categories](#categories)
   - [purchases](#purchases)
   - [exchange_rate_cache](#exchange_rate_cache)
3. [Indexes](#indexes)
4. [Constraints Summary](#constraints-summary)
5. [Seed Data](#seed-data)
6. [Migration Scripts](#migration-scripts)
7. [Design Notes](#design-notes)

---

## Entity Relationship Overview

```
users ──────────────────────────────────────────────┐
  │                                                  │
  │  1:N (owner)                                     │ N:M (via budget_members)
  ▼                                                  ▼
budgets ◄────────────── budget_members ─────────► users
  ▲ │
  │ │ 1:N
  │ ▼
  │ purchases ──► users    (who recorded it)
  │           ──► chats    (where it was recorded)
  │           ──► categories (what it was classified as)
  │
  └──────────────── chats (active_budget_id, nullable FK)

categories
  ├── system categories  (budget_id IS NULL, is_system = true)
  └── budget-specific    (budget_id IS NOT NULL, is_system = false)
```

---

## Tables

### `users`

Stores every Telegram user who has ever interacted with the bot.

```sql
CREATE TABLE users (
    id                 UUID        PRIMARY KEY,
    telegram_user_id   BIGINT      UNIQUE NOT NULL,
    telegram_username  TEXT,
    personal_chat_id   BIGINT      UNIQUE,
    created_at         TIMESTAMPTZ NOT NULL,
    default_currency   CHAR(3)
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `id` | `UUID` | No | Internal primary key |
| `telegram_user_id` | `BIGINT` | No | Telegram's own numeric user ID. Globally unique in Telegram. |
| `telegram_username` | `TEXT` | Yes | Telegram `@username` — may be absent; updated on each interaction |
| `personal_chat_id` | `BIGINT` | Yes | ID of the 1-on-1 private chat between this user and the bot. `NULL` until the user sends a direct message to the bot. Used for proactive notifications. |
| `created_at` | `TIMESTAMPTZ` | No | UTC timestamp of first interaction |
| `default_currency` | `CHAR(3)` | Yes | ISO 4217 code of the user's preferred currency (e.g. `RUB`, `USD`). When set, purchases without an explicit currency token in the message are recorded in this currency (converted to the budget's base currency). `NULL` until set via `/setcurrency`. |

**Notes:**
- `personal_chat_id` is populated on the first private-chat message and kept up to date via `POST /users/ensure`.
- A user row is created (or updated) on every incoming Telegram message via `POST /users/ensure`.

---

### `chats`

Represents a Telegram chat (private or group) where purchases have been recorded.

```sql
CREATE TABLE chats (
    id               UUID        PRIMARY KEY,
    telegram_chat_id BIGINT      UNIQUE NOT NULL,
    is_group         BOOLEAN     NOT NULL        DEFAULT false,
    title            TEXT,
    active_budget_id UUID                        REFERENCES budgets(id)
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `id` | `UUID` | No | Internal primary key |
| `telegram_chat_id` | `BIGINT` | No | Telegram's chat ID. Negative for groups/supergroups; positive for private chats. |
| `is_group` | `BOOLEAN` | No | `true` for group and supergroup chats, `false` for private |
| `title` | `TEXT` | Yes | Group/channel title; `NULL` for private chats |
| `active_budget_id` | `UUID` | Yes | FK → `budgets.id`. The budget currently active for this chat. `NULL` until the first purchase is recorded, at which point a personal budget is auto-created (or reused) and linked here. Can be changed via the `/setbudget` command. |

**Notes:**
- A chat row is upserted the first time any message arrives from that chat.
- `telegram_chat_id` is the lookup key when resolving a `MessageReference` during reply-based delete.
- `active_budget_id` determines which budget purchases in this chat are charged to. The first purchase in a chat triggers auto-creation of the user's personal budget (if none exists) and sets `active_budget_id` to that budget. A user's personal budget is reused across all chats — it is created once and linked to each new chat on demand.

---

### `budgets`

The central grouping unit. Every purchase belongs to exactly one budget. Budgets have a single base currency — all purchases under a budget are denominated in that currency.

```sql
CREATE TABLE budgets (
    id          UUID        PRIMARY KEY,
    name        TEXT        NOT NULL,
    owner_id    UUID        NOT NULL        REFERENCES users(id),
    currency    CHAR(3)     NOT NULL        DEFAULT 'USD',
    created_at  TIMESTAMPTZ NOT NULL,
    is_personal BOOLEAN     NOT NULL        DEFAULT false
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `id` | `UUID` | No | Internal primary key |
| `name` | `TEXT` | No | Human-readable budget name (e.g. `"Personal"`, `"Family"`) |
| `owner_id` | `UUID` | No | FK → `users.id` — the user who created the budget |
| `currency` | `CHAR(3)` | No | ISO 4217 currency code (e.g. `USD`, `EUR`, `GBP`) |
| `created_at` | `TIMESTAMPTZ` | No | UTC creation timestamp |
| `is_personal` | `BOOLEAN` | No | `true` for auto-created personal budgets; `false` for all manually created shared budgets. Controls which chat types the budget may be assigned to: personal budgets may only be active in private chats; shared budgets may only be active in group chats. |

**Notes:**
- A personal budget (`is_personal = true`) is auto-created for a user on their first purchase in a private chat. It is never created for group chats.
- The owner is automatically added to `budget_members` with `role = 'owner'` when the budget is created.
- Any user who records a purchase in a chat is automatically enrolled in that chat's active budget as a `'contributor'` if they are not already a member.

---

### `budget_members`

Join table between budgets and users. Records who has access to each budget and in what role.

```sql
CREATE TABLE budget_members (
    budget_id UUID        NOT NULL     REFERENCES budgets(id),
    user_id   UUID        NOT NULL     REFERENCES users(id),
    role      TEXT        NOT NULL     CHECK (role IN ('owner', 'contributor')),
    joined_at TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (budget_id, user_id)
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `budget_id` | `UUID` | No | FK → `budgets.id` |
| `user_id` | `UUID` | No | FK → `users.id` |
| `role` | `TEXT` | No | `'owner'` or `'contributor'`. Only the owner can invite others or delete the budget. |
| `joined_at` | `TIMESTAMPTZ` | No | UTC timestamp when the user was added |

**Notes:**
- Composite primary key `(budget_id, user_id)` enforces uniqueness.
- All members of a budget (regardless of role) can record purchases within that budget.
- A purchase can only be deleted by its author or a group chat admin (checked by the bot via Telegram's `GetChatMember` API before calling the delete endpoint).

---

### `categories`

Purchase categories used for labelling and summarisation. Supports a two-level hierarchy: system-wide base categories and optional budget-specific overrides.

```sql
CREATE TABLE categories (
    id         UUID        PRIMARY KEY,
    budget_id  UUID                        REFERENCES budgets(id),
    name       TEXT        NOT NULL,
    keywords   JSONB       NOT NULL        DEFAULT '[]',
    is_system  BOOLEAN     NOT NULL        DEFAULT false,
    created_at TIMESTAMPTZ NOT NULL
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `id` | `UUID` | No | Internal primary key |
| `budget_id` | `UUID` | Yes | FK → `budgets.id`. `NULL` = system category available to all budgets. Non-`NULL` = custom category for that specific budget. |
| `name` | `TEXT` | No | Display name (e.g. `"Food"`, `"Transport"`) |
| `keywords` | `JSONB` | No | Array of lowercase match strings used by `KeywordCategorizationService` (e.g. `["groceries", "supermarket", "продукты"]`) |
| `is_system` | `BOOLEAN` | No | `true` for the seeded system categories; `false` for user-defined budget categories |
| `created_at` | `TIMESTAMPTZ` | No | UTC creation timestamp |

**Categorization lookup order:**
1. Budget-specific categories (`budget_id = <current budget>`) — checked first
2. System categories (`budget_id IS NULL`) — fallback
3. System `"Other"` category — final fallback if no keyword matches

**Notes:**
- The `keywords` JSONB array enables substring or exact match searches via `@>` or `jsonb_array_elements_text`.
- System categories are seeded via migration `003_seed_system_categories.sql` and should not be deleted at runtime.

---

### `purchases`

The primary fact table. Each row represents one recorded purchase.

```sql
CREATE TABLE purchases (
    id                  UUID           PRIMARY KEY,
    budget_id           UUID           NOT NULL     REFERENCES budgets(id),
    user_id             UUID           NOT NULL     REFERENCES users(id),
    chat_id             UUID           NOT NULL     REFERENCES chats(id),
    category_id         UUID           NOT NULL     REFERENCES categories(id),
    amount              NUMERIC(18, 2) NOT NULL,
    label               TEXT           NOT NULL,
    comment             TEXT,
    telegram_message_id BIGINT         NOT NULL,
    created_at          TIMESTAMPTZ    NOT NULL,
    original_amount     NUMERIC(18, 2),
    original_currency   CHAR(3)
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `id` | `UUID` | No | Internal primary key |
| `budget_id` | `UUID` | No | FK → `budgets.id` — the budget this purchase is charged to |
| `user_id` | `UUID` | No | FK → `users.id` — the user who recorded the purchase |
| `chat_id` | `UUID` | No | FK → `chats.id` — the chat where the purchase message was sent |
| `category_id` | `UUID` | No | FK → `categories.id` — resolved category |
| `amount` | `NUMERIC(18,2)` | No | Purchase amount in the budget's base currency after any conversion; two decimal places |
| `label` | `TEXT` | No | Short description used for categorization — the text before the optional `#` separator (e.g. `"groceries"`) |
| `comment` | `TEXT` | Yes | Optional free-text note appended after ` # ` in the message (e.g. `"weekly shop at lidl"`). Stored as-is; **not used for categorization**. `NULL` when no comment was provided. |
| `telegram_message_id` | `BIGINT` | No | Telegram message ID of the original purchase message; used to look up this purchase when the user replies with `/delete` |
| `created_at` | `TIMESTAMPTZ` | No | UTC timestamp of when the purchase was recorded |
| `original_amount` | `NUMERIC(18,2)` | Yes | The amount as entered by the user, in their original currency. `NULL` when no currency conversion occurred (i.e. the message currency matched the budget currency, or no currency was specified). |
| `original_currency` | `CHAR(3)` | Yes | ISO 4217 code of the currency the user specified. `NULL` when no conversion occurred. Always set together with `original_amount`. |

**Notes:**
- `amount` is always stored in the budget's base currency (the currency inherited from `budgets.currency`).
- When conversion occurred, `original_amount` / `original_currency` preserve the user's input for display purposes (e.g. confirmation reply `✅ 500.00 RUB (5.50 EUR) — groceries`). Both columns are `NULL` when no conversion took place.
- `label` and `comment` are parsed in the bot before the API call. The API receives them as two separate fields; it does not re-parse the raw message text.
- The pair `(chat_id, telegram_message_id)` forms a natural unique lookup key for reply-based deletion, but is not enforced as a unique constraint (a user could theoretically re-record on the same message ID if a delete occurred).

---

### `exchange_rate_cache`

Caches exchange rates fetched from the Exchange Rate API to avoid repeated external calls. Rates expire after 12 hours; stale entries are used as fallback if the API is temporarily unavailable.

```sql
CREATE TABLE exchange_rate_cache (
    base_currency   CHAR(3)        NOT NULL,
    target_currency CHAR(3)        NOT NULL,
    rate            NUMERIC(18, 8) NOT NULL,
    fetched_at      TIMESTAMPTZ    NOT NULL,
    PRIMARY KEY (base_currency, target_currency)
);
```

| Column | Type | Nullable | Description |
|---|---|---|---|
| `base_currency` | `CHAR(3)` | No | ISO 4217 base currency code. In practice always `EUR`. |
| `target_currency` | `CHAR(3)` | No | ISO 4217 target currency code (e.g. `RUB`, `USD`). |
| `rate` | `NUMERIC(18,8)` | No | How many units of `target_currency` equal 1 unit of `base_currency`. Eight decimal places for precision on small-denomination currencies. |
| `fetched_at` | `TIMESTAMPTZ` | No | UTC timestamp of when this rate was fetched from the external API. Used to determine staleness (12-hour TTL). |

**Notes:**
- `base_currency` is always `EUR` in practice; the composite PK is kept general for correctness.
- Cross-rates are derived at runtime: `amount × (rate[EUR→to] / rate[EUR→from])`. If either currency is EUR, its rate is treated as 1.0 (no lookup required).
- On upsert, both `rate` and `fetched_at` are overwritten; old values are not retained.

---

## Indexes

```sql
-- Budget summary queries: fetch all purchases for a budget ordered by date
CREATE INDEX ix_purchases_budget_id_created_at
    ON purchases (budget_id, created_at DESC);

-- Per-user purchase history
CREATE INDEX ix_purchases_user_id_created_at
    ON purchases (user_id, created_at DESC);

-- Reply-based delete: resolve all purchases from a Telegram message reference
CREATE INDEX ix_purchases_chat_id_telegram_message_id
    ON purchases (chat_id, telegram_message_id);

-- Look up all budgets a user belongs to
CREATE INDEX ix_budget_members_user_id
    ON budget_members (user_id);

-- Budget-scoped category lookup (NULL budget_id covers system categories)
CREATE INDEX ix_categories_budget_id_name
    ON categories (budget_id, name);

-- Active budget resolution per chat
CREATE INDEX ix_chats_active_budget_id
    ON chats (active_budget_id);
```

| Index | Table | Columns | Purpose |
|---|---|---|---|
| `ix_purchases_budget_id_created_at` | `purchases` | `(budget_id, created_at DESC)` | `GET /budgets/{id}/summary` — fetch all purchases for a budget, newest first |
| `ix_purchases_user_id_created_at` | `purchases` | `(user_id, created_at DESC)` | Per-user history queries and future `/summary` per user |
| `ix_purchases_chat_id_telegram_message_id` | `purchases` | `(chat_id, telegram_message_id)` | `DELETE /purchases/by-message` — look up all purchases from a Telegram reply |
| `ix_budget_members_user_id` | `budget_members` | `(user_id)` | Look up all budgets a given user belongs to |
| `ix_categories_budget_id_name` | `categories` | `(budget_id, name)` | Budget-scoped category lookup; `NULL` budget_id rows serve as the system fallback |
| `ix_chats_active_budget_id` | `chats` | `(active_budget_id)` | Resolve active budget for a chat during purchase recording |

---

## Constraints Summary

| Table | Constraint | Type | Definition |
|---|---|---|---|
| `users` | `users_telegram_user_id_key` | UNIQUE | `telegram_user_id` |
| `users` | `users_personal_chat_id_key` | UNIQUE | `personal_chat_id` |
| `chats` | `chats_telegram_chat_id_key` | UNIQUE | `telegram_chat_id` |
| `chats` | `chats_active_budget_id_fkey` | FK | `active_budget_id → budgets(id)` (nullable) |
| `budgets` | `budgets_owner_id_fkey` | FK | `owner_id → users(id)` |
| `budget_members` | `budget_members_pkey` | PK | `(budget_id, user_id)` |
| `budget_members` | `budget_members_budget_id_fkey` | FK | `budget_id → budgets(id)` |
| `budget_members` | `budget_members_user_id_fkey` | FK | `user_id → users(id)` |
| `budget_members` | `budget_members_role_check` | CHECK | `role IN ('owner', 'contributor')` |
| `categories` | `categories_budget_id_fkey` | FK | `budget_id → budgets(id)` (nullable) |
| `purchases` | `purchases_budget_id_fkey` | FK | `budget_id → budgets(id)` |
| `purchases` | `purchases_user_id_fkey` | FK | `user_id → users(id)` |
| `purchases` | `purchases_chat_id_fkey` | FK | `chat_id → chats(id)` |
| `purchases` | `purchases_category_id_fkey` | FK | `category_id → categories(id)` |
| `exchange_rate_cache` | `exchange_rate_cache_pkey` | PK | `(base_currency, target_currency)` |

---

## Seed Data

Applied by migration `003_seed_system_categories.sql`. All seeded rows have `budget_id = NULL` and `is_system = true`.

| Name | Sample Keywords |
|---|---|
| `Food` | `["food", "groceries", "supermarket", "restaurant", "cafe", "coffee", "lunch", "dinner", "breakfast", "продукты", "еда"]` |
| `Transport` | `["transport", "taxi", "uber", "bus", "metro", "subway", "train", "fuel", "gas", "parking", "такси", "транспорт"]` |
| `Health` | `["health", "pharmacy", "medicine", "doctor", "dentist", "hospital", "аптека", "лекарства"]` |
| `Entertainment` | `["entertainment", "cinema", "movie", "concert", "game", "netflix", "spotify", "кино", "развлечения"]` |
| `Utilities` | `["utilities", "electricity", "water", "internet", "phone", "rent", "коммунальные", "аренда"]` |
| `Other` | `[]` (catch-all fallback — no keywords needed) |

---

## Migration Scripts

| File | Description |
|---|---|
| `001_initial_schema.sql` | Creates all six tables with columns, types, and constraints |
| `002_indexes.sql` | Creates all six indexes listed above |
| `003_seed_system_categories.sql` | Inserts the six system categories with their keyword arrays |
| `004_add_is_personal_to_budgets.sql` | Adds `is_personal BOOLEAN NOT NULL DEFAULT false` to `budgets`; backfills `true` for all rows where `name = 'Personal'` |
| `005_add_default_currency_to_users.sql` | `ALTER TABLE users ADD COLUMN default_currency CHAR(3) NULL` |
| `006_add_original_fields_to_purchases.sql` | Adds `original_amount NUMERIC(18,2) NULL` and `original_currency CHAR(3) NULL` to `purchases` |
| `007_create_exchange_rate_cache.sql` | Creates the `exchange_rate_cache` table with composite PK `(base_currency, target_currency)` |

Scripts are embedded as assembly resources in `MyMoneyTrackingBot.Infrastructure` and applied at application startup by `DatabaseMigrator` using **DbUp**. DbUp tracks applied scripts in a `schemaversions` table and never re-applies a script.

---

## Design Notes

- **No ORM.** All SQL is hand-written and executed via Dapper + Npgsql. This gives full control over query plans and JSONB operations.
- **UUIDs as primary keys.** Generated by the application via `Guid.NewGuid()` before insert. No database-side defaults — the application is the sole writer and always supplies `id` and `created_at` values. The seed migration uses `gen_random_uuid()` and `now()` as inline expressions.
- **`TIMESTAMPTZ` for all timestamps.** All times are stored in UTC. Application code should always pass UTC values.
- **`NUMERIC(18, 2)` for amounts.** Avoids floating-point rounding errors. Two decimal places cover all standard fiat currencies.
- **Budget currency vs. original currency.** The `amount` column on `purchases` is always denominated in the budget's base currency. When a user records a purchase in a different currency (via a message token or `/setcurrency` default), the converted amount is stored in `amount` and the original pre-conversion values are preserved in `original_amount` / `original_currency`. Both optional columns are `NULL` when no conversion took place.
- **JSONB for category keywords.** Allows flexible keyword list storage without a separate junction table. The `@>` operator enables efficient containment queries for keyword matching.
- **Chat → Budget link via `active_budget_id`.** Each chat tracks which budget purchases are charged to. On the first purchase in a chat, `PurchaseService` calls `GetPersonalBudgetForUserAsync` to reuse an existing personal budget (or creates one via `CreatePersonalBudgetAsync`), then persists the link via `SetActiveBudgetAsync`. This means a user has exactly one personal budget across all their chats; the link is per-chat so group chats can have a different shared budget set independently by any member. The `/setbudget` command can reassign `active_budget_id` at any time.
- **Soft-delete not used.** Purchases are hard-deleted. If an audit log is needed in the future, `PurchaseDeletedEvent` provides the hook to write to a separate audit table before deletion.
