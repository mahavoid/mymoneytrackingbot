INSERT INTO budgets (id, name, owner_id, currency, created_at)
VALUES (@Id, @Name, @OwnerId, @Currency, @CreatedAt)
RETURNING id,
          name,
          owner_id   AS OwnerId,
          currency,
          created_at AS CreatedAt;
