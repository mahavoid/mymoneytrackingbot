# Active Design Questions

Inconsistencies found between `IMPLEMENTATION_PLAN.md`, `ARCHITECTURE.md`, `DATABASE_SCHEMA.md`, `BOT_COMMANDS.md`, `CONFIGURATION.md`, and `openapi.yaml`. Each item needs a decision before proceeding.

---

## 1. Endpoint count: "seven" or eight?

The implementation plan (Phase 1.1) says "seven MVP endpoints" and lists 7. But `ARCHITECTURE.md` and `openapi.yaml` define **8** endpoints — the 8th being `PUT /chats/{telegramChatId}/active-budget`. Additionally, of the listed 7, at least two appear non-MVP by the plan's own scope:

- `DELETE /purchases/{id}` is explicitly marked "Non-MVP — deferred to Phase 5" in the OpenAPI spec.
- `POST /budgets/{id}/members` serves shared budgets, which are Phase 5.

**Question:** What is the actual set of MVP endpoints? Should the OpenAPI spec and the plan agree on this?

- [ ] Resolved

**Decision:**


---

## 2. `RegexMessageParser` location: Bot or Infrastructure?

`ADR.md` explicitly states: *"Message parsing will be implemented as a simple local `RegexMessageParser` class within the **Bot layer**."* But the `ARCHITECTURE.md` Infrastructure table lists `RegexMessageParser` as an Infrastructure concern.

**Question:** Which is authoritative — the ADR or the architecture doc?

- [ ] Resolved

**Decision:**


---

## 3. Docker Compose port mismatch for API base URL

In `CONFIGURATION.md`, the Docker Compose example for the **bot** service sets `ApiClient__BaseUrl: http://api:8080/`, but the **api** service in the same example sets `ASPNETCORE_URLS: http://+:5000`. Port 8080 vs 5000.

**Question:** Should the bot's `ApiClient__BaseUrl` be `http://api:5000/` to match?

- [ ] Resolved

**Decision:**


---

## 4. `GetActiveBudgetForChat` vs `GetActiveBudgetForUser`

`ARCHITECTURE.md` defines `IBudgetRepository` with `GetActiveBudgetForChat(chatId)` and the data flow scenario resolves the budget by **chat**. But the implementation plan (Phase 3.2) lists `DapperBudgetRepository` with `GetActiveBudgetForUserAsync` — resolving by **user** instead.

**Question:** Is the budget resolved per chat (as the schema's `chats.active_budget_id` column implies) or per user? These are semantically different.

- [ ] Resolved

**Decision:**


---

## 5. Scenario 1 data flow vs OpenAPI request schema

The `ARCHITECTURE.md` data flow shows `POST /purchases` receiving `{ userId, telegramChatId, amount, label, telegramMessageId }` — using internal `userId` (UUID). But the OpenAPI `RecordPurchaseRequest` requires `telegramUserId` (Telegram's numeric ID), plus `isGroup` and optional `chatTitle`, none of which appear in the flow diagram.

**Question:** Should the data flow diagram be updated to match the actual API contract?

- [ ] Resolved

**Decision:**


---

## 6. `IPurchaseRepository` method mismatch

`ARCHITECTURE.md` lists `IPurchaseRepository` methods as: `Create`, `GetById`, `Delete`. The implementation plan (Phase 3.2) lists `CreateAsync`, `GetByMessageReferenceAsync`, `DeleteAsync`, `GetByBudgetAsync`. `GetById` exists only in the architecture doc. `GetByMessageReference` and `GetByBudget` exist only in the plan. The reply-based delete flow clearly needs `GetByMessageReference`, and budget summary needs `GetByBudget`.

**Question:** Which set of methods is correct? Is `GetById` still needed?

- [ ] Resolved

**Decision:**


---

## 7. `ICategoryRepository` method mismatch

`ARCHITECTURE.md` lists only `GetByBudget`. The implementation plan (Phase 3.2) lists `GetSystemCategoriesAsync`, `GetByBudgetAsync`, `GetByIdAsync`. The `KeywordCategorizationService` presumably needs `GetSystemCategories` to function.

**Question:** Does the architecture doc need updating to include `GetSystemCategories` and `GetById`?

- [ ] Resolved

**Decision:**


---

## 8. `DapperChatRepository` missing from ARCHITECTURE.md

The architecture doc's Infrastructure table lists four Dapper repositories (User, Purchase, Category, Budget) but omits `DapperChatRepository` — even though `IChatRepository` is defined in the Domain layer, the `chats` table exists, and the implementation plan (Phase 3.2) includes it.

**Question:** Should `DapperChatRepository` be added to the architecture's repository list?

- [ ] Resolved

**Decision:**


---

## 9. `created_at DEFAULT now()` contradiction

The inline SQL in `ARCHITECTURE.md` has `DEFAULT now()` on `users.created_at`. But `DATABASE_SCHEMA.md` Design Notes explicitly states: *"No database-side defaults — the application is the sole writer and always supplies id and created_at values."* The `CREATE TABLE` statements in `DATABASE_SCHEMA.md` accordingly have **no** `DEFAULT` clause.

**Question:** Should the architecture doc's inline schema be corrected to remove `DEFAULT now()`?

- [ ] Resolved

**Decision:**


---

## 10. `Async` suffix throughout implementation plan violates coding conventions

The coding conventions (copilot-instructions.md) state: *"For all async methods, do not use the 'Async' suffix."* Yet the implementation plan uses `Async` suffixes everywhere: `EnsureUserExistsAsync`, `RecordPurchaseAsync`, `GetByTelegramUserIdAsync`, etc.

**Question:** Should the plan be updated to drop `Async` suffixes, or should the convention be revised?

- [ ] Resolved

**Decision:**


---

## 11. When is `POST /users/ensure` called — every update or only private chats?

The `ARCHITECTURE.md` Scenario 1 data flow shows `POST /users/ensure` being called **before every purchase** (regardless of chat type). But:

- The Bot section in `ARCHITECTURE.md` says: *"Every update from a **private chat** includes the chat ID in POST /users/ensure"*
- `BOT_COMMANDS.md` Update Types Handled says: *"message — any **private chat message** → Call POST /users/ensure"*

If `/users/ensure` is only called for private-chat messages, a user who first interacts in a **group chat** would not have a record when `POST /purchases` is called, causing a lookup failure.

**Question:** Should `/users/ensure` be called for **every** update (with `personalChatId` set only when from a private chat), not just private chats?

- [ ] Resolved

**Decision:**


---

## 12. `BudgetService` methods incomplete in implementation plan Phase 2

`ARCHITECTURE.md` defines `BudgetService` with 4 methods: `CreateBudget`, `AddMember`, `GetBudgetSummary`, `SetActiveBudgetForChat`. The implementation plan (Phase 2.2.2) only lists `CreateBudgetAsync` and `GetBudgetSummaryAsync`, omitting `AddMember` and `SetActiveBudgetForChat`.

Both are used for non-MVP features (`/invite` and `/setbudget`), but the architecture doc lists them as part of the core Application layer, and the OpenAPI spec includes their endpoints.

**Question:** Should `AddMember` and `SetActiveBudgetForChat` be listed in Phase 2 (implemented with stubs/empty bodies) or deferred entirely to Phase 5?

- [ ] Resolved

**Decision:**

