-- Budget summary queries: fetch all purchases for a budget ordered by date.
CREATE INDEX ix_purchases_budget_id_created_at
    ON purchases (budget_id, created_at DESC);

-- Per-user purchase history.
CREATE INDEX ix_purchases_user_id_created_at
    ON purchases (user_id, created_at DESC);

-- Reply-based delete: resolve all purchases from a Telegram message reference.
CREATE INDEX ix_purchases_chat_id_telegram_message_id
    ON purchases (chat_id, telegram_message_id);

-- Look up all budgets a user belongs to.
CREATE INDEX ix_budget_members_user_id
    ON budget_members (user_id);

-- Budget-scoped category lookup (NULL budget_id covers system categories).
CREATE INDEX ix_categories_budget_id_name
    ON categories (budget_id, name);

-- Active budget resolution per chat.
CREATE INDEX ix_chats_active_budget_id
    ON chats (active_budget_id);