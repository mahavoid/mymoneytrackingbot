SELECT EXISTS (
    SELECT 1
      FROM budget_members
     WHERE budget_id = @BudgetId
       AND user_id   = @UserId
);
