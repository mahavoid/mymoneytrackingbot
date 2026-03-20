SELECT id,
       name,
       owner_id   AS OwnerId,
       currency,
       created_at AS CreatedAt
  FROM budgets
 WHERE owner_id = @UserId
   AND name = 'Personal';
