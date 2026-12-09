-- Wiremit transfers service: database schema (PostgreSQL 16).
-- Loaded automatically by docker compose on the first start of an empty database.

-- A customer is the person sending money.
CREATE TABLE customers (
    id          BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name   TEXT        NOT NULL CHECK (btrim(full_name) <> ''),
    email       TEXT        NOT NULL UNIQUE,
    created_scratchat  TIMESTAMPTZ NOT NULL DEFAULT now()
);
-- A recipient is someone a customer has saved so they can send them money.
-- Each recipient belongs to exactly one customer.
CREATE TABLE recipients (
    id           BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id  BIGINT      NOT NULL REFERENCES customers (id),
    full_name    TEXT        NOT NULL CHECK (btrim(full_name) <> ''),
    created_at   TIMESTAMPTZ NOT NULL DEFAULT now(),

    -- id is already unique on its own; this pair exists only so that
    -- transfers can point at (recipient, customer) with a composite foreign key.
    CONSTRAINT recipients_id_customer_unique UNIQUE (id, customer_id)
);
-- A transfer is one request by a customer to send USD to one of their recipients.
CREATE TABLE transfers (
    id            BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id   BIGINT        NOT NULL REFERENCES customers (id),
    recipient_id  BIGINT        NOT NULL,
    amount        NUMERIC(12,2) NOT NULL,
    fee           NUMERIC(12,2) NOT NULL,
    total         NUMERIC(12,2) NOT NULL,
    status        TEXT          NOT NULL DEFAULT 'PENDING',
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT now(),

    -- The database itself guarantees the recipient belongs to this customer,
    -- even if a row is inserted without going through the API.
    CONSTRAINT transfers_recipient_belongs_to_customer
        FOREIGN KEY (recipient_id, customer_id) REFERENCES recipients (id, customer_id),

    CONSTRAINT transfers_amount_range   CHECK (amount BETWEEN 10 AND 1000),
    CONSTRAINT transfers_fee_minimum    CHECK (fee >= 2.00),
    CONSTRAINT transfers_total_matches  CHECK (total = amount + fee),
    CONSTRAINT transfers_status_valid   CHECK (status IN ('PENDING', 'PAID', 'FAILED', 'CANCELLED'))
);

-- Serves GET /customers/{id}/transfers: filter by customer, already sorted newest first.
CREATE INDEX ix_transfers_customer_created
    ON transfers (customer_id, created_at DESC);

-- Partial index: only PENDING rows are stored in it, so it stays small
-- while query (a) "PENDING transfers older than 1 hour" can use it directly.
CREATE INDEX ix_transfers_pending_created
    ON transfers (created_at)
    WHERE status = 'PENDING';