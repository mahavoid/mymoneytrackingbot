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

OpenAPI covers all 8 endpoints, but the implementation plan need to clarify which are MVP vs non-MVP. The plan should be updated to explicitly mark `DELETE /purchases/{id}` and `POST /budgets/{id}/members` as non-MVP and deferred to Phase 5, leaving 6 true MVP endpoints in Phase 1.1.

If endpoint is already implemented, it should be noted as such in the plan, even if it's non-MVP. 
---

## 2. `RegexMessageParser` location: Bot or Infrastructure?

`ADR.md` explicitly states: *"Message parsing will be implemented as a simple local `RegexMessageParser` class within the **Bot layer**."* But the `ARCHITECTURE.md` Infrastructure table lists `RegexMessageParser` as an Infrastructure concern.

**Question:** Which is authoritative — the ADR or the architecture doc?

- [ ] Resolved

**Decision:**

As per ADR, `RegexMessageParser` is a simple local class in the Bot layer. The architecture doc should be updated to remove it from the Infrastructure table and instead mention it in the Bot section as the chosen message parsing approach for MVP. If future parsing approaches are added (e.g., ML-based), message parsing can be moved to its own service in the Application layer or even an external service, but for now it should be clearly defined as a Bot concern per the ADR. 

---

## 3. Docker Compose port mismatch for API base URL

In `CONFIGURATION.md`, the Docker Compose example for the **bot** service sets `ApiClient__BaseUrl: http://api:8080/`, but the **api** service in the same example sets `ASPNETCORE_URLS: http://+:5000`. Port 8080 vs 5000.

**Question:** Should the bot's `ApiClient__BaseUrl` be `http://api:5000/` to match?

- [ ] Resolved

**Decision:**

The bot's `ApiClient__BaseUrl` should be updated to `http://api:5000/` to match the API service's configured port. This ensures that when running via Docker Compose, the bot can successfully communicate with the API at the correct address and port. The architecture doc and any other references should also be checked for consistency regarding API ports.

---

## 4. `GetActiveBudgetForChat` vs `GetActiveBudgetForUser`

`ARCHITECTURE.md` defines `IBudgetRepository` with `GetActiveBudgetForChat(chatId)` and the data flow scenario resolves the budget by **chat**. But the implementation plan (Phase 3.2) lists `DapperBudgetRepository` with `GetActiveBudgetForUserAsync` — resolving by **user** instead.

**Question:** Is the budget resolved per chat (as the schema's `chats.active_budget_id` column implies) or per user? These are semantically different.

- [ ] Resolved

**Decision:**

The budget should be resolved per chat, as the architecture doc and database schema indicate. The implementation plan should be updated to reflect `GetActiveBudgetForChatAsync` instead of `GetActiveBudgetForUserAsync`. This aligns with the intended design where each chat can have its own active budget, and users within that chat share it. If user-specific budgets are needed in the future, that can be added as a separate feature, but for now the focus should be on chat-level budgets as per the original design.

---

## 5. Scenario 1 data flow vs OpenAPI request schema

The `ARCHITECTURE.md` data flow shows `POST /purchases` receiving `{ userId, telegramChatId, amount, label, telegramMessageId }` — using internal `userId` (UUID). But the OpenAPI `RecordPurchaseRequest` requires `telegramUserId` (Telegram's numeric ID), plus `isGroup` and optional `chatTitle`, none of which appear in the flow diagram.

**Question:** Should the data flow diagram be updated to match the actual API contract?

- [ ] Resolved

**Decision:**

The data flow diagram in `ARCHITECTURE.md` should be updated to match the actual API contract defined in the OpenAPI spec. This means replacing `userId` with `telegramUserId`, adding `isGroup` and `chatTitle` to the request payload, and ensuring that the flow reflects how the API expects to receive data. The bot, calling the API, does not have access to internal `userId` and must use `telegramUserId` instead, so the diagram should reflect the real data being sent. This will improve clarity and ensure that all documentation is consistent with the implemented API.

---

## 6. `IPurchaseRepository` method mismatch

`ARCHITECTURE.md` lists `IPurchaseRepository` methods as: `Create`, `GetById`, `Delete`. The implementation plan (Phase 3.2) lists `CreateAsync`, `GetByMessageReferenceAsync`, `DeleteAsync`, `GetByBudgetAsync`. `GetById` exists only in the architecture doc. `GetByMessageReference` and `GetByBudget` exist only in the plan. The reply-based delete flow clearly needs `GetByMessageReference`, and budget summary needs `GetByBudget`.

**Question:** Which set of methods is correct? Is `GetById` still needed?

- [ ] Resolved

**Decision:**

The correct list of methods for `IPurchaseRepository` should be:
- `Create`
- `GetByMessageReference`
- `GetByBudget`
- `DeleteByMessageReference`

`ARCHITECTURE.md` and all other documents should be updated to reflect this method set, and also current implementation of `IPurchaseRepository` and `DapperPurchaseRepository` should be updated accordingly. Unused sql commands and methods (like `GetById`) should be removed to avoid confusion.
---

## 7. `ICategoryRepository` method mismatch

`ARCHITECTURE.md` lists only `GetByBudget`. The implementation plan (Phase 3.2) lists `GetSystemCategoriesAsync`, `GetByBudgetAsync`, `GetByIdAsync`. The `KeywordCategorizationService` presumably needs `GetSystemCategories` to function.

**Question:** Does the architecture doc need updating to include `GetSystemCategories` and `GetById`?

- [ ] Resolved

**Decision:**

The correct set of methods for `ICategoryRepository` should be:
- `GetSystemCategories`
- `GetByBudget`
- `GetById`

The architecture doc should be updated to include all three methods, and the implementation of `ICategoryRepository` and `DapperCategoryRepository` should be updated accordingly. 

---

## 8. `DapperChatRepository` missing from ARCHITECTURE.md

The architecture doc's Infrastructure table lists four Dapper repositories (User, Purchase, Category, Budget) but omits `DapperChatRepository` — even though `IChatRepository` is defined in the Domain layer, the `chats` table exists, and the implementation plan (Phase 3.2) includes it.

**Question:** Should `DapperChatRepository` be added to the architecture's repository list?

- [ ] Resolved

**Decision:**

DapperChatRepository should be added to the architecture doc's.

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

Yes, all the documents should be updated to remove the `Async` suffix from method names to align with the project coding conventions. This includes the implementation plan, architecture doc, and any other references. The method names should be `EnsureUserExists`, `RecordPurchase`, `GetByTelegramUserId`, etc., without the `Async` suffix, while still being implemented as asynchronous methods in C#. This will ensure consistency across the codebase and documentation.

---

## 11. When is `POST /users/ensure` called — every update or only private chats?

The `ARCHITECTURE.md` Scenario 1 data flow shows `POST /users/ensure` being called **before every purchase** (regardless of chat type). But:

- The Bot section in `ARCHITECTURE.md` says: *"Every update from a **private chat** includes the chat ID in POST /users/ensure"*
- `BOT_COMMANDS.md` Update Types Handled says: *"message — any **private chat message** → Call POST /users/ensure"*

If `/users/ensure` is only called for private-chat messages, a user who first interacts in a **group chat** would not have a record when `POST /purchases` is called, causing a lookup failure.

**Question:** Should `/users/ensure` be called for **every** update (with `personalChatId` set only when from a private chat), not just private chats?

- [ ] Resolved

**Decision:**

`POST /users/ensure` should be called for every update that leads to a purchase being recorded, regardless of chat type. The request payload can include `personalChatId` only when the message is from a private chat, and omit it for group chats. This ensures that every user interacting with the bot is accounted for in the database, preventing lookup failures when recording purchases from group chats. The architecture doc and bot commands documentation should be updated to reflect this consistent behavior.

---

## 12. `BudgetService` methods incomplete in implementation plan Phase 2

`ARCHITECTURE.md` defines `BudgetService` with 4 methods: `CreateBudget`, `AddMember`, `GetBudgetSummary`, `SetActiveBudgetForChat`. The implementation plan (Phase 2.2.2) only lists `CreateBudgetAsync` and `GetBudgetSummaryAsync`, omitting `AddMember` and `SetActiveBudgetForChat`.

Both are used for non-MVP features (`/invite` and `/setbudget`), but the architecture doc lists them as part of the core Application layer, and the OpenAPI spec includes their endpoints.

**Question:** Should `AddMember` and `SetActiveBudgetForChat` be listed in Phase 2 (implemented with stubs/empty bodies) or deferred entirely to Phase 5?

- [ ] Resolved

**Decision:**

Missing methods should be added to the implementation plan. If the methods are non-MVP, they should be included in the plan with a note that they are non-MVP -- in phase 5. If they are already implemented, that should be noted in the plan, even if they are non-MVP. This ensures that the plan accurately reflects the current state of the codebase and the intended future work.