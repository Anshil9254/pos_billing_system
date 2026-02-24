-- Create promo_codes table
CREATE TABLE IF NOT EXISTS promo_codes (
    promo_id SERIAL PRIMARY KEY,
    code VARCHAR(50) NOT NULL UNIQUE,
    discount_type VARCHAR(20) NOT NULL DEFAULT 'Percentage',
    value DECIMAL(18, 2) NOT NULL,
    scope VARCHAR(20) NOT NULL DEFAULT 'Global',
    target_id INT NULL,
    min_order_amount DECIMAL(18, 2) NULL,
    max_discount_amount DECIMAL(18, 2) NULL,
    start_date TIMESTAMP NOT NULL,
    end_date TIMESTAMP NOT NULL,
    usage_limit INT NULL,
    usage_count INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC'),
    store_id INT NULL,
    CONSTRAINT fk_promo_codes_stores FOREIGN KEY (store_id) REFERENCES stores(store_id) ON DELETE SET NULL
);

-- Create index on code for faster lookups
CREATE INDEX IF NOT EXISTS idx_promo_codes_code ON promo_codes(code);
