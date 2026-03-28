INSERT INTO users (id, telegram_user_id, telegram_username, personal_chat_id, created_at)
VALUES (@Id, @TelegramUserId, @TelegramUsername, @PersonalChatId, @CreatedAt)
ON CONFLICT (telegram_user_id) DO UPDATE
   SET telegram_username = COALESCE(EXCLUDED.telegram_username, users.telegram_username),
       personal_chat_id  = COALESCE(EXCLUDED.personal_chat_id, users.personal_chat_id)
RETURNING id,
          telegram_user_id   AS TelegramUserId,
          telegram_username  AS TelegramUsername,
          personal_chat_id   AS PersonalChatId,
          default_currency   AS DefaultCurrency,
          created_at         AS CreatedAt;
