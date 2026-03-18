-- Seed system categories for keyword-based categorization.
-- Rows are inserted only when a category with the same name and system scope does not already exist.

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Food',
    '["food", "groceries", "supermarket", "restaurant", "cafe", "coffee", "lunch", "dinner", "breakfast", "продукты", "еда"]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Food'
);

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Transport',
    '["transport", "taxi", "uber", "bus", "metro", "subway", "train", "fuel", "gas", "parking", "такси", "транспорт"]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Transport'
);

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Health',
    '["health", "pharmacy", "medicine", "doctor", "dentist", "hospital", "аптека", "лекарства"]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Health'
);

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Entertainment',
    '["entertainment", "cinema", "movie", "concert", "game", "netflix", "spotify", "кино", "развлечения"]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Entertainment'
);

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Utilities',
    '["utilities", "electricity", "water", "internet", "phone", "rent", "коммунальные", "аренда"]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Utilities'
);

INSERT INTO categories (
    name,
    keywords,
    is_system
)
SELECT
    'Other',
    '[]'::jsonb,
    true
WHERE NOT EXISTS (
    SELECT 1
    FROM categories
    WHERE budget_id IS NULL
      AND is_system = true
      AND name = 'Other'
);