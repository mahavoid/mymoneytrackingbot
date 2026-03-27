INSERT INTO budgets (id, name, owner_id, currency, created_at, is_personal)
VALUES (@Id, @Name, @OwnerId, @Currency, @CreatedAt, @IsPersonal)
RETURNING id,
          name,
          owner_id    AS OwnerId,
          currency,
          created_at  AS CreatedAt,
          is_personal AS IsPersonal;
