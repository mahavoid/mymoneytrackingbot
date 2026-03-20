SELECT id,
       budget_id   AS BudgetId,
       name        AS Name,
       keywords::text AS Keywords,
       is_system   AS IsSystem,
       created_at  AS CreatedAt
  FROM categories
 WHERE is_system = true
 ORDER BY name;
