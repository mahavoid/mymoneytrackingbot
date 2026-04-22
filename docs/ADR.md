## Architecture Decision Record

### Message Parsing Implementation

Message parsing will be implemented as a simple local `RegexMessageParser` class within the Bot layer, rather than as a shared service in the Infrastructure layer.

### Budget Resolution by Chat, Not User

The active budget is resolved per **chat** via `GetActiveBudgetForChat(chatId)`, not per user. The `chats` table holds `active_budget_id`, and each chat can independently point to a different budget. This aligns with the database schema design where `chats.active_budget_id` drives purchase routing.

### POST /users/ensure Called for Every Update

`POST /users/ensure` is called for **every** incoming message update (not just private-chat messages) to ensure the user record exists before any purchase can be recorded. The `personalChatId` field is included only when the message originates from a private chat. This prevents lookup failures when a user's first interaction is in a group chat.

### No Database-Side Defaults for Timestamps

All `created_at` / `joined_at` timestamps are supplied by the application layer. The database schema has no `DEFAULT now()` clauses — the application is the sole writer and always provides these values explicitly. This ensures deterministic behavior and testability.

### No Auto-Budget Assignment for Any Chat

When `RecordPurchase` is called for a chat (private or group) that has no active budget assigned, `PurchaseService` throws `NoBudgetAssignedException`. The API maps this exception to **HTTP 422 Unprocessable Entity**. The bot silently discards any purchase message that receives a 422 response, sending no reply. A budget must be explicitly created via `/createbudget` and assigned to the chat before purchases can be recorded. This replaces the old behaviour where personal budgets were auto-created on a private chat's first purchase, giving the user no control over the budget's currency.

### Auto-Enrollment of Budget Members on First Purchase

Users are automatically enrolled as `'contributor'` members of a chat's active budget the first time they record a purchase in that chat (if they are not already a member). This replaces an explicit `/invite` flow. The owner of a budget is already a member via the `'owner'` role set at creation time; auto-enrollment is only a no-op for them. The check-and-enroll call is idempotent: `IsMember` is checked first, and `AddMember` is only called when the result is `false`.

### Manual Budget Creation via `/createbudget`

Auto-creation of personal budgets on first purchase was removed because it gave users no control over the budget's currency (it was hardcoded to `EUR`). Both private and group chats now require an explicit `/createbudget` command before purchases can be recorded.

A multi-step questionnaire (name → currency → confirmation keyboard) collects the required fields. `IsPersonal` is determined automatically from the chat type (private → `true`, group → `false`), removing it from user-facing decisions. After creation the bot immediately calls `PUT /chats/{id}/active-budget` so the chat can start recording purchases without an additional step.

Conversation state (questionnaire progress) is held in an in-memory `ConcurrentDictionary` singleton (`BudgetCreationSessionStore`). This is acceptable for a single-instance bot; state is lost on restart, at which point the user can simply run `/createbudget` again. Double-tapping ✅ Create is safe: the second tap finds no session and replies with "Session expired" without creating a duplicate budget.

### Delete Permission: Author or Group Admin

A purchase can only be deleted by the user who recorded it (the author) or, in group chats, by a group chat administrator or creator. The bot determines admin status by calling Telegram's `GetChatMember` API before forwarding the delete request to the backend. The `isAdmin` flag is passed in the `DELETE /purchases/by-message` request body. The backend enforces: if `requestingUser.Id != purchase.UserId && !isAdmin` → throw `ForbiddenException` (HTTP 403). This removes the earlier requirement that the deleter be a budget member.

### Currency Resolution Order

When a purchase message includes a currency token (e.g. `500 RUB groceries` or `500 rub groceries`), that currency is used. Purchase-message currency tokens are parsed case-insensitively and normalized to uppercase before reaching the application layer. If no currency is specified in the message, the user's `default_currency` (set via `/setcurrency`) is used. If the user has no default, the budget's base currency is used and no conversion is performed. This three-level cascade (`message → user default → budget`) keeps explicit intent highest-priority while providing a useful per-user fallback without requiring every message to include a currency code.

### EUR as the On-Demand Rate Cache Base Currency

Exchange rates are fetched from the Exchange Rate API on demand and cached per `(base_currency, target_currency)` pair for 12 hours. The base currency is always `EUR`; rates are stored as "how many target per 1 EUR". Cross-rates are derived without additional API calls: `amount × (rate[EUR→to] / rate[EUR→from])`. When either side of a conversion is EUR, its rate is treated as 1.0 and the corresponding lookup is skipped. The composite primary key `(base_currency, target_currency)` is kept general for correctness even though `base_currency` is always `EUR` in practice.

### Cross-Rate Formula

To convert an amount from currency A to currency B without storing A→B pairs directly: `convertedAmount = amount × (rateEUR_B / rateEUR_A)`, where `rateEUR_X` is the number of units of X per 1 EUR. This avoids an N² cache of all possible pairs and means only ~N rows are needed (one per supported non-EUR currency). Special case: if either side is EUR, its rate is exactly 1.0 — no cache lookup needed.

### Stale Cache Fallback Strategy

If a cached rate exists but is older than 12 hours, the converter attempts a fresh API fetch. If the API call fails (network error, rate limit, etc.), the stale cached value is used rather than rejecting the transaction. This prioritises availability over freshness in degraded conditions. If no cached rate exists at all and the API call fails, `UnsupportedCurrencyException` is thrown, which the bot surfaces to the user as an unsupported-currency error message.

### `is_personal` Stored as a Column, Not Derived from Budget Name

`Budget.IsPersonal` is stored as an explicit `is_personal BOOLEAN` column rather than being derived from `budget.name == "Personal"`. The name-based approach was fragile: any budget coincidentally named "Personal" would be treated as a personal budget. The stored column makes intent explicit and is the single source of truth. Migration `004` backfills existing rows using the name convention as a one-time seed, after which the column drives all logic. The `SelectPersonalBudgetForUser` query now filters on `is_personal = true` instead of `name = 'Personal'`.
