## Architecture Decision Record

### Message Parsing Implementation

Message parsing will be implemented as a simple local `RegexMessageParser` class within the Bot layer, rather than as a shared service in the Infrastructure layer.

### Budget Resolution by Chat, Not User

The active budget is resolved per **chat** via `GetActiveBudgetForChat(chatId)`, not per user. The `chats` table holds `active_budget_id`, and each chat can independently point to a different budget. This aligns with the database schema design where `chats.active_budget_id` drives purchase routing.

### POST /users/ensure Called for Every Update

`POST /users/ensure` is called for **every** incoming message update (not just private-chat messages) to ensure the user record exists before any purchase can be recorded. The `personalChatId` field is included only when the message originates from a private chat. This prevents lookup failures when a user's first interaction is in a group chat.

### No Database-Side Defaults for Timestamps

All `created_at` / `joined_at` timestamps are supplied by the application layer. The database schema has no `DEFAULT now()` clauses — the application is the sole writer and always provides these values explicitly. This ensures deterministic behavior and testability.

### Group Chat Purchase Recording — No Auto-Budget Assignment

When `RecordPurchase` is called for a group chat that has no active budget assigned, `PurchaseService` throws `GroupChatNoBudgetException`. Personal budgets are **never** automatically assigned to group chats. The API maps this exception to **HTTP 422 Unprocessable Entity**. The bot silently discards any purchase message that receives a 422 response, sending no reply to the group. A budget must be explicitly assigned to a group chat via `PUT /chats/{telegramChatId}/active-budget` before purchases can be recorded.

### Auto-Enrollment of Budget Members on First Purchase

Users are automatically enrolled as `'contributor'` members of a chat's active budget the first time they record a purchase in that chat (if they are not already a member). This replaces an explicit `/invite` flow. The owner of a personal budget (auto-created on first purchase) is already a member via the `'owner'` role; auto-enrollment is only a no-op for them. The check-and-enroll call is idempotent: `IsMember` is checked first, and `AddMember` is only called when the result is `false`.

### Delete Permission: Author or Group Admin

A purchase can only be deleted by the user who recorded it (the author) or, in group chats, by a group chat administrator or creator. The bot determines admin status by calling Telegram's `GetChatMember` API before forwarding the delete request to the backend. The `isAdmin` flag is passed in the `DELETE /purchases/by-message` request body. The backend enforces: if `requestingUser.Id != purchase.UserId && !isAdmin` → throw `ForbiddenException` (HTTP 403). This removes the earlier requirement that the deleter be a budget member.

### `is_personal` Stored as a Column, Not Derived from Budget Name

`Budget.IsPersonal` is stored as an explicit `is_personal BOOLEAN` column rather than being derived from `budget.name == "Personal"`. The name-based approach was fragile: any budget coincidentally named "Personal" would be treated as a personal budget. The stored column makes intent explicit and is the single source of truth. Migration `004` backfills existing rows using the name convention as a one-time seed, after which the column drives all logic. The `SelectPersonalBudgetForUser` query now filters on `is_personal = true` instead of `name = 'Personal'`.