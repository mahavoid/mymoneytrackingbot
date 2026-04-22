-- Append new keywords to existing system categories.
-- Edit only the requested_keywords CTE below.
-- Use exact category names from 003_seed_system_categories.sql.
-- Keywords are normalized to lowercase and merged without duplicates.

WITH requested_keywords(category_name, keyword) AS (
    SELECT NULL::text, NULL::text
    WHERE FALSE

    -- Example rows:
    -- UNION ALL SELECT 'Транспорт / Такси', 'uber'
    -- UNION ALL SELECT 'Питание / Продукты / Общая', 'spar'
    -- UNION ALL SELECT 'Медицина / Медикаменты', 'витамины'

    UNION ALL SELECT 'Жильё / Ремонт и обслуживание', 'инструменты'
    UNION ALL SELECT 'Жильё / Ремонт и обслуживание', 'хозяйство'
    UNION ALL SELECT 'Питание / Продукты / Сладости', 'углеводы'
    UNION ALL SELECT 'Питание / Продукты / Сладости', 'вкусни'
    UNION ALL SELECT 'Питание / Продукты / Сладости', 'ништяки'
    UNION ALL SELECT 'Питание / Продукты / Общая', 'водичка'
    UNION ALL SELECT 'Питание / Продукты / Общая', 'припасы'
    UNION ALL SELECT 'Медицина / Другие расходы', 'анализы'
    UNION ALL SELECT 'Социальные расходы / Помощь семье и друзьям', 'матпомощь родителям'
    UNION ALL SELECT 'Питание / Продукты / Питание вне дома', 'кофе'
    UNION ALL SELECT 'Питание / Продукты / Питание вне дома', 'ужин'
    UNION ALL SELECT 'Питание / Продукты / Питание вне дома', 'обед'
    UNION ALL SELECT 'Питание / Продукты / Питание вне дома', 'доставка'
    UNION ALL SELECT 'Коммунальные платежи / Другие платежи', 'бухгалтер'
    UNION ALL SELECT 'Коммунальные платежи / Другие платежи', 'бухгалтерка'
    UNION ALL SELECT 'Питание / Продукты / Питание вне дома', 'напитки'
    UNION ALL SELECT 'Жильё / Другие расходы', 'мари'
    UNION ALL SELECT 'Транспорт / Другой транспорт', 'проезд'
),
normalized_keywords AS (
    SELECT
        trim(category_name) AS category_name,
        lower(trim(keyword)) AS keyword
    FROM requested_keywords
    WHERE trim(coalesce(category_name, '')) <> ''
      AND trim(coalesce(keyword, '')) <> ''
),
target_categories AS (
    SELECT
        c.id,
        nk.keyword
    FROM categories c
    JOIN normalized_keywords nk ON nk.category_name = c.name
    WHERE c.budget_id IS NULL
      AND c.is_system = true
),
existing_keywords AS (
    SELECT
        c.id,
        jsonb_array_elements_text(c.keywords) AS keyword
    FROM categories c
    WHERE c.id IN (SELECT DISTINCT id FROM target_categories)
),
merged_keywords AS (
    SELECT
        id,
        to_jsonb(array_agg(DISTINCT keyword ORDER BY keyword)) AS keywords
    FROM (
        SELECT id, keyword FROM target_categories
        UNION ALL
        SELECT id, keyword FROM existing_keywords
    ) AS all_keywords
    GROUP BY id
)
UPDATE categories c
SET keywords = mk.keywords
FROM merged_keywords mk
WHERE c.id = mk.id;
