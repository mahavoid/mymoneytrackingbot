ALTER TABLE purchases
    ADD COLUMN original_amount   NUMERIC(18, 2) NULL,
    ADD COLUMN original_currency CHAR(3)        NULL;
