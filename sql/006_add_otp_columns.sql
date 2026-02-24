DO $$ 
BEGIN 
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'users' AND column_name = 'otp_code') THEN
        ALTER TABLE users ADD COLUMN otp_code VARCHAR(6);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'users' AND column_name = 'otp_expiry') THEN
        ALTER TABLE users ADD COLUMN otp_expiry TIMESTAMP WITH TIME ZONE;
    END IF;
END $$;
