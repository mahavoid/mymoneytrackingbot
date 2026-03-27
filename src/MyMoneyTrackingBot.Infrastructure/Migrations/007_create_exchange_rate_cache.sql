CREATE TABLE exchange_rate_cache (
    id              BIGSERIAL      PRIMARY KEY,
    base_currency   CHAR(3)        NOT NULL,
    target_currency CHAR(3)        NOT NULL,
    rate            NUMERIC(18, 8) NOT NULL,
    fetched_at      TIMESTAMPTZ    NOT NULL
);

CREATE INDEX ix_exchange_rate_cache_lookup
    ON exchange_rate_cache (base_currency, target_currency, fetched_at DESC);
