SELECT id,
       name,
       owner_id   AS OwnerId,
       currency,
       created_at AS CreatedAt
  FROM budgets
 WHERE id = @Id;
