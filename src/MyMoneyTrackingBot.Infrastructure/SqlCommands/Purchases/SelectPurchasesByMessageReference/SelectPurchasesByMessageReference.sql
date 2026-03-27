SELECT p.id,
       p.budget_id           AS BudgetId,
       p.user_id             AS UserId,
       p.chat_id             AS ChatId,
       p.category_id         AS CategoryId,
       p.amount,
       p.label,
       p.comment,
       p.original_amount     AS OriginalAmount,
       p.original_currency   AS OriginalCurrency,
       p.telegram_message_id AS TelegramMessageId,
       p.created_at          AS CreatedAt
  FROM purchases p
  JOIN chats c ON c.id = p.chat_id
 WHERE c.telegram_chat_id    = @TelegramChatId
   AND p.telegram_message_id = @TelegramMessageId;
