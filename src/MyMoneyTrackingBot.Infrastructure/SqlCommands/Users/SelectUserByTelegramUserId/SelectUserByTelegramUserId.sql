SELECT id,
       telegram_user_id   AS TelegramUserId,
       telegram_username  AS TelegramUsername,
       personal_chat_id   AS PersonalChatId,
       default_currency   AS DefaultCurrency,
       created_at         AS CreatedAt
  FROM users
 WHERE telegram_user_id = @TelegramUserId;
