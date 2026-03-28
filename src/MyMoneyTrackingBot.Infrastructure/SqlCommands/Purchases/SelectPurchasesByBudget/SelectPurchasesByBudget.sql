SELECT id,
       budget_id           AS BudgetId,
       user_id             AS UserId,
       chat_id             AS ChatId,
       category_id         AS CategoryId,
       amount,
       label,
       comment,
       original_amount     AS OriginalAmount,
       original_currency   AS OriginalCurrency,
       telegram_message_id AS TelegramMessageId,
       created_at          AS CreatedAt
  FROM purchases
 WHERE budget_id = @BudgetId
   AND (@From IS NULL OR created_at >= @From)
   AND (@To   IS NULL OR created_at <  @To)
 ORDER BY created_at DESC;
