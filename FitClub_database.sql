-- FitClub: PostgreSQL schema, normalized to 3NF
-- Run in an empty PostgreSQL database.
-- The staging table demonstrates import of the customer's denormalized source data.

BEGIN;

CREATE TABLE clients (
    client_id       BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    last_name       VARCHAR(60) NOT NULL,
    first_name      VARCHAR(60) NOT NULL,
    middle_name     VARCHAR(60),
    phone           VARCHAR(20) NOT NULL UNIQUE,
    email           VARCHAR(120) UNIQUE,
    birth_date      DATE,
    registration_date DATE NOT NULL DEFAULT CURRENT_DATE
);

CREATE TABLE positions (
    position_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    position_name VARCHAR(80) NOT NULL UNIQUE,
    description TEXT
);

CREATE TABLE trainers (
    trainer_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    position_id BIGINT NOT NULL REFERENCES positions(position_id),
    last_name VARCHAR(60) NOT NULL,
    first_name VARCHAR(60) NOT NULL,
    middle_name VARCHAR(60),
    phone VARCHAR(20) UNIQUE,
    email VARCHAR(120) UNIQUE,
    hire_date DATE NOT NULL
);

CREATE TABLE subscription_types (
    subscription_type_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    type_name VARCHAR(80) NOT NULL UNIQUE,
    duration_days INTEGER NOT NULL CHECK (duration_days > 0),
    price NUMERIC(10,2) NOT NULL CHECK (price >= 0),
    visit_limit INTEGER CHECK (visit_limit IS NULL OR visit_limit > 0),
    description TEXT
);

CREATE TABLE subscriptions (
    subscription_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    client_id BIGINT NOT NULL REFERENCES clients(client_id),
    subscription_type_id BIGINT NOT NULL REFERENCES subscription_types(subscription_type_id),
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    status VARCHAR(20) NOT NULL DEFAULT 'active'
        CHECK (status IN ('active', 'expired', 'frozen', 'cancelled')),
    CHECK (end_date >= start_date)
);

CREATE TABLE classes (
    class_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trainer_id BIGINT NOT NULL REFERENCES trainers(trainer_id),
    class_name VARCHAR(100) NOT NULL,
    starts_at TIMESTAMP WITH TIME ZONE NOT NULL,
    duration_minutes INTEGER NOT NULL CHECK (duration_minutes > 0),
    room VARCHAR(40),
    capacity INTEGER NOT NULL CHECK (capacity > 0)
);

CREATE TABLE visits (
    visit_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    client_id BIGINT NOT NULL REFERENCES clients(client_id),
    subscription_id BIGINT REFERENCES subscriptions(subscription_id),
    class_id BIGINT REFERENCES classes(class_id),
    visited_at TIMESTAMP WITH TIME ZONE NOT NULL,
    visit_type VARCHAR(20) NOT NULL CHECK (visit_type IN ('club', 'class')),
    CHECK (
        (visit_type = 'class' AND class_id IS NOT NULL) OR
        (visit_type = 'club' AND class_id IS NULL)
    )
);

CREATE TABLE payment_methods (
    payment_method_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    method_name VARCHAR(40) NOT NULL UNIQUE
);

CREATE TABLE additional_services (
    service_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    service_name VARCHAR(100) NOT NULL UNIQUE,
    price NUMERIC(10,2) NOT NULL CHECK (price >= 0),
    description TEXT
);

CREATE TABLE payments (
    payment_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    client_id BIGINT NOT NULL REFERENCES clients(client_id),
    subscription_id BIGINT REFERENCES subscriptions(subscription_id),
    service_id BIGINT REFERENCES additional_services(service_id),
    payment_method_id BIGINT NOT NULL REFERENCES payment_methods(payment_method_id),
    paid_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    amount NUMERIC(10,2) NOT NULL CHECK (amount > 0),
    payment_status VARCHAR(20) NOT NULL DEFAULT 'paid'
        CHECK (payment_status IN ('paid', 'pending', 'refunded')),
    -- A payment is assigned either to a subscription or to an additional service.
    CHECK (
        (subscription_id IS NOT NULL AND service_id IS NULL) OR
        (subscription_id IS NULL AND service_id IS NOT NULL)
    )
);

CREATE INDEX idx_subscriptions_client ON subscriptions(client_id);
CREATE INDEX idx_classes_starts_at ON classes(starts_at);
CREATE INDEX idx_visits_client_date ON visits(client_id, visited_at);
CREATE INDEX idx_payments_client_date ON payments(client_id, paid_at);

-- Denormalized source example: a single row repeats client, trainer, class,
-- subscription and payment descriptions. This is a staging table only.
CREATE TABLE import_fitclub_raw (
    raw_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    client_full_name VARCHAR(180),
    client_phone VARCHAR(20),
    client_email VARCHAR(120),
    subscription_name VARCHAR(80),
    subscription_price NUMERIC(10,2),
    subscription_start DATE,
    subscription_end DATE,
    trainer_full_name VARCHAR(180),
    trainer_position VARCHAR(80),
    class_name VARCHAR(100),
    class_starts_at TIMESTAMP WITH TIME ZONE,
    room VARCHAR(40),
    payment_method VARCHAR(40),
    payment_amount NUMERIC(10,2),
    payment_date TIMESTAMP WITH TIME ZONE
);

-- Example source rows. Replace these with the customer's actual spreadsheet rows.
INSERT INTO import_fitclub_raw
(client_full_name, client_phone, client_email, subscription_name, subscription_price,
 subscription_start, subscription_end, trainer_full_name, trainer_position,
 class_name, class_starts_at, room, payment_method, payment_amount, payment_date)
VALUES
('Иванов Иван Иванович', '+79990000001', 'ivanov@example.com', 'Месячный', 3500,
 '2026-12-01', '2026-12-31', 'Петров Алексей Сергеевич', 'Тренер',
 'Йога', '2026-12-20 18:00:00+03', 'Зал 1', 'Карта', 3500, '2026-12-01 10:00:00+03'),
('Сидорова Анна Павловна', '+79990000002', 'sidorova@example.com', 'Разовое посещение', 500,
 '2026-12-10', '2026-12-10', 'Петров Алексей Сергеевич', 'Тренер',
 'Функциональная тренировка', '2026-12-21 19:00:00+03', 'Зал 2', 'Наличные', 500, '2026-12-10 12:00:00+03');

-- One-time migration example from staging into normalized reference tables.
-- DISTINCT prevents duplicate reference rows. ON CONFLICT makes reruns safe.
INSERT INTO clients (last_name, first_name, middle_name, phone, email)
SELECT DISTINCT
       split_part(client_full_name, ' ', 1),
       split_part(client_full_name, ' ', 2),
       NULLIF(split_part(client_full_name, ' ', 3), ''),
       client_phone, client_email
FROM import_fitclub_raw
WHERE client_full_name IS NOT NULL AND client_phone IS NOT NULL
ON CONFLICT (phone) DO NOTHING;

INSERT INTO positions (position_name)
SELECT DISTINCT trainer_position
FROM import_fitclub_raw
WHERE trainer_position IS NOT NULL
ON CONFLICT (position_name) DO NOTHING;

INSERT INTO trainers (position_id, last_name, first_name, middle_name)
SELECT DISTINCT p.position_id,
       split_part(r.trainer_full_name, ' ', 1),
       split_part(r.trainer_full_name, ' ', 2),
       NULLIF(split_part(r.trainer_full_name, ' ', 3), '')
FROM import_fitclub_raw r
JOIN positions p ON p.position_name = r.trainer_position
WHERE r.trainer_full_name IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM trainers t
      WHERE t.last_name = split_part(r.trainer_full_name, ' ', 1)
        AND t.first_name = split_part(r.trainer_full_name, ' ', 2)
        AND t.position_id = p.position_id
  );

INSERT INTO subscription_types (type_name, duration_days, price)
SELECT DISTINCT subscription_name,
       GREATEST(COALESCE(subscription_end - subscription_start, 1), 1),
       subscription_price
FROM import_fitclub_raw
WHERE subscription_name IS NOT NULL AND subscription_price IS NOT NULL
ON CONFLICT (type_name) DO NOTHING;

INSERT INTO payment_methods (method_name)
SELECT DISTINCT payment_method
FROM import_fitclub_raw
WHERE payment_method IS NOT NULL
ON CONFLICT (method_name) DO NOTHING;

INSERT INTO classes (trainer_id, class_name, starts_at, duration_minutes, room, capacity)
SELECT DISTINCT t.trainer_id, r.class_name, r.class_starts_at, 60,
       r.room, 20
FROM import_fitclub_raw r
JOIN trainers t
  ON t.last_name = split_part(r.trainer_full_name, ' ', 1)
 AND t.first_name = split_part(r.trainer_full_name, ' ', 2)
WHERE r.class_name IS NOT NULL AND r.class_starts_at IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM classes c
      WHERE c.trainer_id = t.trainer_id
        AND c.class_name = r.class_name
        AND c.starts_at = r.class_starts_at
  );

-- Migrate issued subscriptions. A client + type + start/end date tuple is
-- used as the demo natural key to avoid duplicate rows on script reruns.
INSERT INTO subscriptions (client_id, subscription_type_id, start_date, end_date, status)
SELECT DISTINCT c.client_id, st.subscription_type_id,
       r.subscription_start, r.subscription_end,
       CASE WHEN r.subscription_end < CURRENT_DATE THEN 'expired' ELSE 'active' END
FROM import_fitclub_raw r
JOIN clients c ON c.phone = r.client_phone
JOIN subscription_types st ON st.type_name = r.subscription_name
WHERE r.subscription_start IS NOT NULL AND r.subscription_end IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM subscriptions s
      WHERE s.client_id = c.client_id
        AND s.subscription_type_id = st.subscription_type_id
        AND s.start_date = r.subscription_start
        AND s.end_date = r.subscription_end
  );

-- Migrate payments for subscriptions. In production, add a source payment ID
-- to the import file and use it as an idempotency key.
INSERT INTO payments
(client_id, subscription_id, payment_method_id, paid_at, amount, payment_status)
SELECT DISTINCT c.client_id, s.subscription_id, pm.payment_method_id,
       r.payment_date, r.payment_amount, 'paid'
FROM import_fitclub_raw r
JOIN clients c ON c.phone = r.client_phone
JOIN payment_methods pm ON pm.method_name = r.payment_method
JOIN subscription_types st ON st.type_name = r.subscription_name
JOIN subscriptions s
  ON s.client_id = c.client_id
 AND s.subscription_type_id = st.subscription_type_id
 AND s.start_date = r.subscription_start
 AND s.end_date = r.subscription_end
WHERE r.payment_date IS NOT NULL AND r.payment_amount > 0
  AND NOT EXISTS (
      SELECT 1 FROM payments p
      WHERE p.client_id = c.client_id
        AND p.subscription_id = s.subscription_id
        AND p.payment_method_id = pm.payment_method_id
        AND p.paid_at = r.payment_date
        AND p.amount = r.payment_amount
  );

COMMIT;

-- Example report: number of visits per client
SELECT c.client_id, c.last_name, c.first_name, COUNT(v.visit_id) AS visits_count
FROM clients c
LEFT JOIN visits v ON v.client_id = c.client_id
GROUP BY c.client_id, c.last_name, c.first_name
ORDER BY visits_count DESC;
