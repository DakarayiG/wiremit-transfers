-- Sample data. All names and emails are made up.
-- Runs once, right after schema.sql, on an empty database, so ids start at 1.
--
-- Dates are relative to now() so the demo queries always return rows,
-- whatever day a reviewer runs them:
--   * "this month" rows are placed between the start of the current UTC month and now(),
--     so they stay in this month even on the 1st;
--   * two PENDING rows are older than 1 hour and one is newer, for query (a);
--   * customer 4 has a saved recipient but has never sent a transfer, for query (c).

INSERT INTO customers (full_name, email) VALUES
    ('Tendai Moyo',     'tendai.moyo@example.com'),      -- id 1
    ('Rudo Chikwanha',  'rudo.chikwanha@example.com'),   -- id 2
    ('Farai Ndlovu',    'farai.ndlovu@example.com'),     -- id 3
    ('Nyasha Mutasa',   'nyasha.mutasa@example.com');    -- id 4, never sends

INSERT INTO recipients (customer_id, full_name) VALUES
    (1, 'Chipo Moyo'),         -- id 1
    (1, 'Tatenda Sibanda'),    -- id 2
    (2, 'Kudzai Chikwanha'),   -- id 3
    (2, 'Blessing Dube'),      -- id 4
    (3, 'Tsitsi Ndlovu'),      -- id 5
    (4, 'Simba Mutasa');       -- id 6

-- Transfers this month: created_at = month_start + (now() - month_start) * fraction.
-- Fees follow the rule: max(2.00, round(amount * 3%, 2)).
INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status, created_at)
SELECT v.customer_id, v.recipient_id, v.amount, v.fee, v.amount + v.fee, v.status,
       date_trunc('month', now(), 'UTC')
           + (now() - date_trunc('month', now(), 'UTC')) * v.fraction
FROM (VALUES
    (1, 1,  100.00,  3.00, 'PAID',      0.10),
    (1, 2,  250.00,  7.50, 'PAID',      0.40),
    (1, 1, 1000.00, 30.00, 'PAID',      0.70),
    (2, 3,   75.50,  2.27, 'PAID',      0.20),   -- 2.265 rounds up to 2.27
    (2, 4,   50.00,  2.00, 'FAILED',    0.50),   -- 1.50 raised to the 2.00 minimum
    (3, 5,  500.00, 15.00, 'PAID',      0.30),
    (3, 5,   20.00,  2.00, 'CANCELLED', 0.60)
) AS v (customer_id, recipient_id, amount, fee, status, fraction);

-- Transfers at a fixed age: PENDING ones for query (a), and some from last month.
INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status, created_at)
SELECT v.customer_id, v.recipient_id, v.amount, v.fee, v.amount + v.fee, v.status,
       v.created_at
FROM (VALUES
    (1, 2, 120.00,  3.60, 'PENDING',   now() - interval '3 hours'),     -- in query (a)
    (2, 3, 300.00,  9.00, 'PENDING',   now() - interval '2 days'),      -- in query (a)
    (3, 5,  66.67,  2.00, 'PENDING',   now() - interval '10 minutes'),  -- too new for (a)
    (1, 1,  45.00,  2.00, 'PAID',      date_trunc('month', now(), 'UTC') - interval '3 days'),
    (2, 4, 800.00, 24.00, 'PAID',      date_trunc('month', now(), 'UTC') - interval '10 days'),
    (3, 5, 150.00,  4.50, 'CANCELLED', date_trunc('month', now(), 'UTC') - interval '20 days')
) AS v (customer_id, recipient_id, amount, fee, status, created_at);