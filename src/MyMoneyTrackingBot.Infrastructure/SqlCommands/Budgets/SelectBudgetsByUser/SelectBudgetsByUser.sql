SELECT b.id,
       b.name,
       b.owner_id    AS OwnerId,
       b.currency,
       b.created_at  AS CreatedAt,
       b.is_personal AS IsPersonal
  FROM budgets b
  JOIN budget_members bm ON bm.budget_id = b.id
 WHERE bm.user_id = @UserId
 ORDER BY b.created_at;
