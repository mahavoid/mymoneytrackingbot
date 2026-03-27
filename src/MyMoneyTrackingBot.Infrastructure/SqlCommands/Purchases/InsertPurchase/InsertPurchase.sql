INSERT INTO purchases (id, budget_id, user_id, chat_id, category_id, amount, label, comment, original_amount, original_currency, telegram_message_id, created_at)
VALUES (@Id, @BudgetId, @UserId, @ChatId, @CategoryId, @Amount, @Label, @Comment, @OriginalAmount, @OriginalCurrency, @TelegramMessageId, @CreatedAt)
RETURNING id,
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
          created_at          AS CreatedAt;
