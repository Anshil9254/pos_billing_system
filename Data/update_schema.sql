-- Migration: Add upi_id to stores if missing
DO $$ 
BEGIN 
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='stores' AND column_name='upi_id') THEN 
        ALTER TABLE stores ADD COLUMN upi_id VARCHAR(50); 
    END IF; 
END $$;

-- Migration: Add discount to bills if missing
DO $$ 
BEGIN 
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='bills' AND column_name='discount') THEN 
        ALTER TABLE bills ADD COLUMN discount DECIMAL(18,2) NOT NULL DEFAULT 0; 
    END IF; 
END $$;

-- Migration: Add store_id to promo_codes if missing
DO $$ 
BEGIN 
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='promo_codes' AND column_name='store_id') THEN 
        ALTER TABLE promo_codes ADD COLUMN store_id INTEGER NULL REFERENCES stores(store_id); 
    END IF; 
END $$;
