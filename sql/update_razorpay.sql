-- Migration to add Razorpay fields and remove UPI/QR fields

-- Update stores table
ALTER TABLE stores DROP COLUMN IF EXISTS upi_id;
ALTER TABLE stores DROP COLUMN IF EXISTS qrcode_path;
ALTER TABLE stores ADD COLUMN IF NOT EXISTS razorpay_key_id VARCHAR(100);
ALTER TABLE stores ADD COLUMN IF NOT EXISTS razorpay_key_secret VARCHAR(100);

-- Update users table
ALTER TABLE users DROP COLUMN IF EXISTS upi_id;
ALTER TABLE users ADD COLUMN IF NOT EXISTS razorpay_key_id VARCHAR(100);
ALTER TABLE users ADD COLUMN IF NOT EXISTS razorpay_key_secret VARCHAR(100);

-- Update payments table
ALTER TABLE payments ADD COLUMN IF NOT EXISTS transaction_id VARCHAR(100);
