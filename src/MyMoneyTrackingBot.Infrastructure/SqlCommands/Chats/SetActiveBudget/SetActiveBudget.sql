UPDATE chats
   SET active_budget_id = @BudgetId
 WHERE id = @ChatId;
