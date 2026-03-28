UPDATE users
   SET default_currency = @DefaultCurrency
 WHERE telegram_user_id = @TelegramUserId;
