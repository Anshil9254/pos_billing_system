-- Create Tables Script with Seed Data (PostgreSQL Compatible)

-- Drop everything first to ensure clean state
DROP TABLE IF EXISTS "payments" CASCADE;
DROP TABLE IF EXISTS "bill_items" CASCADE;
DROP TABLE IF EXISTS "bills" CASCADE;
DROP TABLE IF EXISTS "stock_logs" CASCADE;
DROP TABLE IF EXISTS "inventory" CASCADE;
DROP TABLE IF EXISTS "products" CASCADE;
DROP TABLE IF EXISTS "categories" CASCADE;
DROP TABLE IF EXISTS "customers" CASCADE;
DROP TABLE IF EXISTS "users" CASCADE;
DROP TABLE IF EXISTS "roles" CASCADE;
DROP TABLE IF EXISTS "stores" CASCADE;
DROP TABLE IF EXISTS "store_payments" CASCADE;
DROP TABLE IF EXISTS "__EFMigrationsHistory" CASCADE;

-- Create Tables
CREATE TABLE "roles" (
    "role_id" SERIAL PRIMARY KEY,
    "role_name" TEXT NOT NULL,
    "description" TEXT
);

CREATE TABLE "stores" (
    "store_id" SERIAL PRIMARY KEY,
    "store_name" TEXT NOT NULL,
    "address" TEXT,
    "contact_number" TEXT,
    "upi_id" TEXT,
    "qrcode_path" TEXT,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE "users" (
    "user_id" SERIAL PRIMARY KEY,
    "full_name" TEXT NOT NULL,
    "email" TEXT NOT NULL,
    "password_hash" TEXT NOT NULL,
    "role_id" INTEGER NOT NULL,
    "store_id" INTEGER,
    "upi_id" TEXT,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_users_roles" FOREIGN KEY ("role_id") REFERENCES "roles" ("role_id") ON DELETE RESTRICT,
    CONSTRAINT "fk_users_stores" FOREIGN KEY ("store_id") REFERENCES "stores" ("store_id") ON DELETE SET NULL
);

CREATE TABLE "customers" (
    "customer_id" SERIAL PRIMARY KEY,
    "name" TEXT NOT NULL,
    "phone" TEXT,
    "email" TEXT,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE "categories" (
    "category_id" SERIAL PRIMARY KEY,
    "category_name" TEXT NOT NULL,
    "description" TEXT,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE "products" (
    "product_id" SERIAL PRIMARY KEY,
    "product_name" TEXT NOT NULL,
    "sku" TEXT NOT NULL,
    "category_id" INTEGER NOT NULL,
    "store_id" INTEGER,
    "price" DECIMAL(18,2) NOT NULL,
    "description" TEXT,
    "image_url" TEXT,
    "is_active" BOOLEAN NOT NULL DEFAULT TRUE,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_products_categories" FOREIGN KEY ("category_id") REFERENCES "categories" ("category_id") ON DELETE RESTRICT,
    CONSTRAINT "fk_products_stores" FOREIGN KEY ("store_id") REFERENCES "stores" ("store_id") ON DELETE SET NULL
);

CREATE TABLE "inventory" (
    "inventory_id" SERIAL PRIMARY KEY,
    "product_id" INTEGER NOT NULL UNIQUE,
    "quantity" INTEGER NOT NULL,
    "low_stock_threshold" INTEGER NOT NULL,
    "last_updated" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_inventory_products" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE CASCADE
);

CREATE TABLE "bills" (
    "bill_id" SERIAL PRIMARY KEY,
    "bill_number" TEXT NOT NULL UNIQUE,
    "user_id" INTEGER NOT NULL,
    "customer_id" INTEGER,
    "subtotal" DECIMAL(18,2) NOT NULL,
    "tax" DECIMAL(18,2) NOT NULL,
    "discount" DECIMAL(18,2) NOT NULL DEFAULT 0,
    "total" DECIMAL(18,2) NOT NULL,
    "paid_amount" DECIMAL(18,2) NOT NULL DEFAULT 0,
    "balance" DECIMAL(18,2) NOT NULL DEFAULT 0,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_bills_users" FOREIGN KEY ("user_id") REFERENCES "users" ("user_id") ON DELETE RESTRICT,
    CONSTRAINT "fk_bills_customers" FOREIGN KEY ("customer_id") REFERENCES "customers" ("customer_id") ON DELETE SET NULL
);

CREATE TABLE "bill_items" (
    "bill_item_id" SERIAL PRIMARY KEY,
    "bill_id" INTEGER NOT NULL,
    "product_id" INTEGER NOT NULL,
    "price" DECIMAL(18,2) NOT NULL,
    "quantity" INTEGER NOT NULL,
    "total" DECIMAL(18,2) NOT NULL,
    CONSTRAINT "fk_bill_items_bills" FOREIGN KEY ("bill_id") REFERENCES "bills" ("bill_id") ON DELETE CASCADE,
    CONSTRAINT "fk_bill_items_products" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE RESTRICT
);

CREATE TABLE "payments" (
    "payment_id" SERIAL PRIMARY KEY,
    "bill_id" INTEGER NOT NULL,
    "payment_method" TEXT NOT NULL,
    "amount" DECIMAL(18,2) NOT NULL,
    "payment_status" TEXT NOT NULL,
    "payment_date" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_payments_bills" FOREIGN KEY ("bill_id") REFERENCES "bills" ("bill_id") ON DELETE CASCADE
);

CREATE TABLE "stock_logs" (
    "log_id" SERIAL PRIMARY KEY,
    "product_id" INTEGER NOT NULL,
    "change_type" TEXT NOT NULL,
    "quantity" INTEGER NOT NULL,
    "remarks" TEXT,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "fk_stock_logs_products" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE CASCADE
);

-- SEED DATA -----------------------------------------------------

-- Roles
INSERT INTO "roles" ("role_name", "description") VALUES 
('Admin', 'System Administrator'),
('Manager', 'Store Manager'),
('Cashier', 'Process Bills and Payments');

-- Stores
INSERT INTO "stores" ("store_name", "address", "contact_number", "upi_id", "is_active") VALUES 
('Main Street Store', '123 Main St', '9998887771', 'store1@upi', TRUE),
('City Center Mall', '456 Market Rd', '9998887772', 'store2@upi', TRUE);

-- Users (Passwords in Plain Text)
INSERT INTO "users" ("full_name", "email", "password_hash", "role_id", "store_id", "is_active") VALUES 
('Super Admin', 'admin@pos.com', 'admin123', 1, NULL, TRUE),
('Manager Store A', 'manager@storea.com', 'manager123', 2, 1, TRUE),
('Manager Store B', 'manager@storeb.com', 'manager123', 2, 2, TRUE),
('Cashier Store A', 'cashier@storea.com', 'cashier123', 3, 1, TRUE),
('Cashier Store B', 'cashier@storeb.com', 'cashier123', 3, 2, TRUE);

-- Categories
INSERT INTO "categories" ("category_name", "description") VALUES 
('Electronics', 'Gadgets and devices'),
('Groceries', 'Daily essentials'),
('Clothing', 'Apparel');

-- Products (Store 1)
INSERT INTO "products" ("product_name", "sku", "category_id", "store_id", "price", "description", "is_active") VALUES 
('Smartphone X', 'PH-001', 1, 1, 15000.00, 'Latest model', TRUE),
('Rice 5kg', 'GR-001', 2, 1, 450.00, 'Basmati Rice', TRUE);

-- Products (Store 2)
INSERT INTO "products" ("product_name", "sku", "category_id", "store_id", "price", "description", "is_active") VALUES 
('Laptop Pro', 'LP-001', 1, 2, 55000.00, 'High performance', TRUE);

-- Inventory
INSERT INTO "inventory" ("product_id", "quantity", "low_stock_threshold", "last_updated") VALUES 
(1, 50, 5, CURRENT_TIMESTAMP),
(2, 100, 10, CURRENT_TIMESTAMP),
(3, 20, 2, CURRENT_TIMESTAMP);
