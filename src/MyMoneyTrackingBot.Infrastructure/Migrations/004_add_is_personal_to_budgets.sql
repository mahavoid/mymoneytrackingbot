ALTER TABLE budgets
    ADD COLUMN is_personal BOOLEAN NOT NULL DEFAULT false;

UPDATE budgets
   SET is_personal = true
 WHERE name = 'Personal';
