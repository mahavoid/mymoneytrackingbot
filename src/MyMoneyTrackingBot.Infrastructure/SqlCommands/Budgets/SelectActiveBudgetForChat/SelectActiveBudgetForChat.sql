SELECT b.id,
       b.name,
       b.owner_id    AS OwnerId,
       b.currency,
       b.created_at  AS CreatedAt,
       b.is_personal AS IsPersonal
  FROM budgets b
  JOIN chats c ON c.active_budget_id = b.id
 WHERE c.id = @ChatId;
