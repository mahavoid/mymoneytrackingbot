-- Enable UUID generation function used by DEFAULT gen_random_uuid().
CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE users (
    id                 UUID        PRIMARY KEY         DEFAULT gen_random_uuid(),
    telegram_user_id   BIGINT      UNIQUE NOT NULL,
    telegram_username  TEXT,
    personal_chat_id   BIGINT      UNIQUE,
    created_at         TIMESTAMPTZ NOT NULL            DEFAULT now()
);

CREATE TABLE budgets (
    id         UUID        PRIMARY KEY     DEFAULT gen_random_uuid(),
    name       TEXT        NOT NULL,
    owner_id   UUID        NOT NULL        REFERENCES users(id),
    currency   CHAR(3)     NOT NULL        DEFAULT 'USD',
    created_at TIMESTAMPTZ NOT NULL        DEFAULT now()
);

CREATE TABLE chats (
    id               UUID        PRIMARY KEY     DEFAULT gen_random_uuid(),
    telegram_chat_id BIGINT      UNIQUE NOT NULL,
    is_group         BOOLEAN     NOT NULL        DEFAULT false,
    title            TEXT,
    active_budget_id UUID                        REFERENCES budgets(id)
);

CREATE TABLE budget_members (
    budget_id UUID        NOT NULL     REFERENCES budgets(id),
    user_id   UUID        NOT NULL     REFERENCES users(id),
    role      TEXT        NOT NULL     CHECK (role IN ('owner', 'contributor')),
    joined_at TIMESTAMPTZ NOT NULL     DEFAULT now(),
    PRIMARY KEY (budget_id, user_id)
);

CREATE TABLE categories (
    id         UUID        PRIMARY KEY     DEFAULT gen_random_uuid(),
    budget_id  UUID                        REFERENCES budgets(id),
    name       TEXT        NOT NULL,
    keywords   JSONB       NOT NULL        DEFAULT '[]',
    is_system  BOOLEAN     NOT NULL        DEFAULT false,
    created_at TIMESTAMPTZ NOT NULL        DEFAULT now()
);

CREATE TABLE purchases (
    id                  UUID           PRIMARY KEY     DEFAULT gen_random_uuid(),
    budget_id           UUID           NOT NULL        REFERENCES budgets(id),
    user_id             UUID           NOT NULL        REFERENCES users(id),
    chat_id             UUID           NOT NULL        REFERENCES chats(id),
    category_id         UUID           NOT NULL        REFERENCES categories(id),
    amount              NUMERIC(18, 2) NOT NULL,
    label               TEXT           NOT NULL,
    comment             TEXT,
    telegram_message_id BIGINT         NOT NULL,
    created_at          TIMESTAMPTZ    NOT NULL        DEFAULT now()
);