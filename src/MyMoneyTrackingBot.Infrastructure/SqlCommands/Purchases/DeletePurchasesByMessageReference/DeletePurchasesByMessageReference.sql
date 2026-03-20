DELETE FROM purchases
 WHERE chat_id IN (
           SELECT id
             FROM chats
            WHERE telegram_chat_id = @TelegramChatId
       )
   AND telegram_message_id = @TelegramMessageId;
