
-- Database Schema and Seed Data for POS Billing System

-- Drops for clean slate (Optional)
DROP TABLE IF EXISTS payments CASCADE;
DROP TABLE IF EXISTS bill_items CASCADE;
DROP TABLE IF EXISTS bills CASCADE;
DROP TABLE IF EXISTS customers CASCADE;
DROP TABLE IF EXISTS stock_logs CASCADE;
DROP TABLE IF EXISTS inventories CASCADE;
DROP TABLE IF EXISTS products CASCADE;
DROP TABLE IF EXISTS categories CASCADE;
DROP TABLE IF EXISTS users CASCADE;
DROP TABLE IF EXISTS roles CASCADE;
DROP TABLE IF EXISTS stores CASCADE;

-- 1. Stores Table
CREATE TABLE IF NOT EXISTS stores (
    store_id SERIAL PRIMARY KEY,
    store_name VARCHAR(100) NOT NULL,
    address TEXT,
    contact_number VARCHAR(20),
    upi_id VARCHAR(100),
    qrcode_path TEXT,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 2. Roles Table
CREATE TABLE IF NOT EXISTS roles (
    role_id SERIAL PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE,
    description TEXT
);

-- 3. Users Table
CREATE TABLE IF NOT EXISTS users (
    user_id SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(100) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL, -- Plain text as per requirement
    role_id INT NOT NULL REFERENCES roles(role_id),
    store_id INT REFERENCES stores(store_id),
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 4. Categories Table
CREATE TABLE IF NOT EXISTS categories (
    category_id SERIAL PRIMARY KEY,
    category_name VARCHAR(100) NOT NULL UNIQUE,
    description TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 5. Products Table
CREATE TABLE IF NOT EXISTS products (
    product_id SERIAL PRIMARY KEY,
    product_name VARCHAR(200) NOT NULL,
    sku VARCHAR(50) NOT NULL UNIQUE,
    category_id INT NOT NULL REFERENCES categories(category_id),
    store_id INT REFERENCES stores(store_id),
    price DECIMAL(10, 2) NOT NULL,
    description TEXT,
    image_url TEXT,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 6. Inventory Table
CREATE TABLE IF NOT EXISTS inventories (
    product_id INT PRIMARY KEY REFERENCES products(product_id) ON DELETE CASCADE,
    quantity INT NOT NULL DEFAULT 0,
    low_stock_threshold INT DEFAULT 10,
    last_updated TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 7. Stock Logs Table
CREATE TABLE IF NOT EXISTS stock_logs (
    log_id SERIAL PRIMARY KEY,
    product_id INT NOT NULL REFERENCES products(product_id) ON DELETE CASCADE,
    change_type INT NOT NULL, -- 0: In, 1: Out, 2: Adjustment
    quantity INT NOT NULL,
    remarks TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 8. Customers Table
CREATE TABLE IF NOT EXISTS customers (
    customer_id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    phone VARCHAR(20) UNIQUE,
    email VARCHAR(100),
    address TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 9. Bills Table
CREATE TABLE IF NOT EXISTS bills (
    bill_id SERIAL PRIMARY KEY,
    bill_number VARCHAR(50) NOT NULL UNIQUE,
    customer_id INT REFERENCES customers(customer_id),
    user_id INT NOT NULL REFERENCES users(user_id),
    subtotal DECIMAL(10, 2) NOT NULL,
    tax DECIMAL(10, 2) NOT NULL,
    discount DECIMAL(10, 2) DEFAULT 0,
    total DECIMAL(10, 2) NOT NULL,
    status VARCHAR(20) DEFAULT 'Pending',
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- 10. Bill Items Table
CREATE TABLE IF NOT EXISTS bill_items (
    bill_item_id SERIAL PRIMARY KEY,
    bill_id INT NOT NULL REFERENCES bills(bill_id) ON DELETE CASCADE,
    product_id INT NOT NULL REFERENCES products(product_id),
    quantity INT NOT NULL,
    price DECIMAL(10, 2) NOT NULL,
    total DECIMAL(10, 2) NOT NULL
);

-- 11. Payments Table
CREATE TABLE IF NOT EXISTS payments (
    payment_id SERIAL PRIMARY KEY,
    bill_id INT NOT NULL UNIQUE REFERENCES bills(bill_id) ON DELETE CASCADE,
    amount DECIMAL(10, 2) NOT NULL,
    payment_method VARCHAR(50) NOT NULL,
    transaction_id VARCHAR(100),
    payment_date TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Indexes
CREATE INDEX IF NOT EXISTS idx_products_store_id ON products(store_id);
CREATE INDEX IF NOT EXISTS idx_users_store_id ON users(store_id);
CREATE INDEX IF NOT EXISTS idx_bills_user_id ON bills(user_id);
CREATE INDEX IF NOT EXISTS idx_bills_customer_id ON bills(customer_id);

-- =============================================
-- SEED DATA
-- =============================================

-- 1. Roles
INSERT INTO roles (role_name, description) VALUES 
('Admin', 'System Administrator'),
('Manager', 'Store Manager'),
('Cashier', 'Process Bills and Payments');

-- 2. Stores
INSERT INTO stores (store_name, address, contact_number, upi_id) VALUES 
('Main Street Store', '123 Main St', '9998887771', 'store1@upi'),
('City Center Mall', '456 Market Rd', '9998887772', 'store2@upi');

-- 3. Users (Passwords are PLAIN TEXT as per requirement)
-- Note: Assuming Serial IDs: 1=Admin, 2=Manager, 3=Cashier
-- Stores: 1=Main St, 2=City Center

INSERT INTO users (full_name, email, password_hash, role_id, store_id) VALUES 
-- Super Admin (Role 1)
('Super Admin', 'admin@pos.com', 'admin123', 1, NULL),
-- Managers (Role 2)
('Manager Store A', 'manager@storea.com', 'manager123', 2, 1),
('Manager Store B', 'manager@storeb.com', 'manager123', 2, 2),
-- Cashiers (Role 3)
('Cashier Store A', 'cashier@storea.com', 'cashier123', 3, 1),
('Cashier Store B', 'cashier@storeb.com', 'cashier123', 3, 2);

-- 4. Categories
INSERT INTO categories (category_name, description) VALUES 
('Electronics', 'Gadgets and devices'),
('Groceries', 'Daily essentials'),
('Clothing', 'Apparel');

-- 5. Products & Inventory
-- Using a DO block to insert products and inventory linking dynamically or just manual inserts if IDs are predictable
-- For simplicity in SQL script (assuming clean serials):
-- Electronics=1, Groceries=2, Clothing=3

INSERT INTO products (product_name, sku, category_id, store_id, price, description) VALUES 
('Smartphone X', 'PH-001', 1, 1, 15000.00, 'Latest model'),
('Rice 5kg', 'GR-001', 2, 1, 450.00, 'Basmati Rice'),
('Laptop Pro', 'LP-001', 1, 2, 55000.00, 'High performance');

-- 6. Inventory
INSERT INTO inventories (product_id, quantity, low_stock_threshold) VALUES 
(1, 50, 5),  -- Smartphone
(2, 100, 10), -- Rice
(3, 20, 2);   -- Laptop
