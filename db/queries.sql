-- Reporting queries for the Wiremit transfers service.
-- Run all three against the docker compose database with:
--   docker compose exec db psql -U wiremit -d wiremit -f /sql/queries.sql

-- Oldest first, because those are the most overdue.
-- The partial index ix_transfers_pending_created covers the WHERE clause.
SELECT t.id                        AS transfer_id,
       c.full_name                 AS customer,
       r.full_name                 AS recipient,
       t.amount,
       t.fee,
       t.total,
       t.created_at,
       date_trunc('minute', now() - t.created_at) AS pending_for
FROM transfers t
JOIN customers  c ON c.id = t.customer_id
JOIN recipients r ON r.id = t.recipient_id
WHERE t.status = 'PENDING'
  AND t.created_at < now() - interval '1 hour'
ORDER BY t.created_at;

-- CANCELLED and FAILED transfers are left out: no money moved and no fee was earned.
-- The date filter is a half-open range [start of month, start of next month),
-- so it uses created_at directly instead of wrapping it in a function.
SELECT c.id          AS customer_id,
       c.full_name   AS customer,
       count(*)      AS transfers,
       sum(t.amount) AS total_amount,
       sum(t.fee)    AS total_fees
FROM transfers t
JOIN customers c ON c.id = t.customer_id
WHERE t.status IN ('PENDING', 'PAID')
  AND t.created_at >= date_trunc('month', now(), 'UTC')
  AND t.created_at <  date_trunc('month', now(), 'UTC') + interval '1 month'
GROUP BY c.id, c.full_name
ORDER BY total_amount DESC;


-- NOT EXISTS reads as the question being asked, and stops at the first match per customer.
SELECT c.id, c.full_name, c.email, c.created_at
FROM customers c
WHERE NOT EXISTS (
    SELECT 1 FROM transfers t WHERE t.customer_id = c.id
)
ORDER BY c.id;
