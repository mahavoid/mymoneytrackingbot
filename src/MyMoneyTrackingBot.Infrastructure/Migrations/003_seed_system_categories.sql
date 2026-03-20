-- Seed system categories for keyword-based categorization.
-- Rows are inserted only when a category with the same name and system scope does not already exist.

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Food',
    '["food", "groceries", "supermarket", "restaurant", "cafe", "coffee", "lunch", "dinner", "breakfast", "продукты", "еда"]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Food'
);

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Transport',
    '["transport", "taxi", "uber", "bus", "metro", "subway", "train", "fuel", "gas", "parking", "такси", "транспорт"]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Transport'
);

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Health',
    '["health", "pharmacy", "medicine", "doctor", "dentist", "hospital", "аптека", "лекарства"]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Health'
);

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Entertainment',
    '["entertainment", "cinema", "movie", "concert", "game", "netflix", "spotify", "кино", "развлечения"]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Entertainment'
);

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Utilities',
    '["utilities", "electricity", "water", "internet", "phone", "rent", "коммунальные", "аренда"]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Utilities'
);

INSERT INTO categories (
    id,
    name,
    keywords,
    is_system,
    created_at
)
SELECT
    gen_random_uuid(),
    'Other',
    '[]'::jsonb,
    true,
    now()
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Other'
);