SELECT id,
       telegram_chat_id   AS TelegramChatId,
       is_group           AS IsGroup,
       title              AS Title,
       active_budget_id   AS ActiveBudgetId
  FROM chats
 WHERE telegram_chat_id = @TelegramChatId;
