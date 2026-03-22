INSERT INTO chats (id, telegram_chat_id, is_group, title, active_budget_id)
VALUES (@Id, @TelegramChatId, @IsGroup, @Title, @ActiveBudgetId)
ON CONFLICT (telegram_chat_id) DO UPDATE
   SET is_group = EXCLUDED.is_group,
       title    = COALESCE(EXCLUDED.title, chats.title),
       active_budget_id = COALESCE(EXCLUDED.active_budget_id, chats.active_budget_id)
RETURNING id,
          telegram_chat_id   AS TelegramChatId,
          is_group           AS IsGroup,
          title              AS Title,
          active_budget_id   AS ActiveBudgetId;
