INSERT INTO chats (id, telegram_chat_id, is_group, title)
VALUES (@Id, @TelegramChatId, @IsGroup, @Title)
ON CONFLICT (telegram_chat_id) DO UPDATE
   SET is_group = EXCLUDED.is_group,
       title    = COALESCE(EXCLUDED.title, chats.title)
RETURNING id,
          telegram_chat_id   AS TelegramChatId,
          is_group           AS IsGroup,
          title              AS Title,
          active_budget_id   AS ActiveBudgetId;
