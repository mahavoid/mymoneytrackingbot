SELECT budget_id  AS BudgetId,
       user_id    AS UserId,
       role,
       joined_at  AS JoinedAt
  FROM budget_members
 WHERE budget_id = @BudgetId;
