SELECT id,
       name,
       owner_id    AS OwnerId,
       currency,
       created_at  AS CreatedAt,
       is_personal AS IsPersonal
  FROM budgets
 WHERE owner_id  = @UserId
   AND is_personal = true;
