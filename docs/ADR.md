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