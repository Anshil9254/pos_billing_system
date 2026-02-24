PRAGMA foreign_keys=OFF;
BEGIN TRANSACTION;
CREATE TABLE IF NOT EXISTS "categories" (

    "category_id" INTEGER NOT NULL CONSTRAINT "PK_categories" PRIMARY KEY AUTOINCREMENT,

    "category_name" TEXT NOT NULL,

    "description" TEXT NULL

);
INSERT INTO categories VALUES(1,'Electronics','Electronic devices and accessories');
INSERT INTO categories VALUES(2,'Clothing & Shoes','Apparel and footwear');
INSERT INTO categories VALUES(3,'Accessories','Fashion accessories');
INSERT INTO categories VALUES(4,'Health & Beauty','Health and beauty products');
INSERT INTO categories VALUES(5,'Other','Miscellaneous items');
CREATE TABLE IF NOT EXISTS "roles" (

    "role_id" INTEGER NOT NULL CONSTRAINT "PK_roles" PRIMARY KEY AUTOINCREMENT,

    "role_name" TEXT NOT NULL

);
INSERT INTO roles VALUES(1,'Admin');
INSERT INTO roles VALUES(2,'Cashier');
CREATE TABLE IF NOT EXISTS "products" (

    "product_id" INTEGER NOT NULL CONSTRAINT "PK_products" PRIMARY KEY AUTOINCREMENT,

    "product_name" TEXT NOT NULL,

    "sku" TEXT NOT NULL,

    "category_id" INTEGER NOT NULL,

    "price" TEXT NOT NULL,

    "description" TEXT NOT NULL,

    "image_url" TEXT NOT NULL,

    "is_active" INTEGER NOT NULL,

    "created_at" TEXT NOT NULL,

    CONSTRAINT "FK_products_categories_category_id" FOREIGN KEY ("category_id") REFERENCES "categories" ("category_id") ON DELETE RESTRICT

);
INSERT INTO products VALUES(1,'Wireless Gaming Mouse','MOUSE-001',1,'29.99','High-performance wireless gaming mouse with customizable RGB lighting','/images/products/mouse.png',1,'2026-01-28 09:20:58.0079899');
INSERT INTO products VALUES(2,'Headphones','HEAD-001',1,'60.0','Premium wireless headphones with noise cancellation','/images/products/headphones.png',1,'2026-01-28 09:20:58.0081599');
INSERT INTO products VALUES(3,'Smartwatch','WATCH-001',1,'150.0','Feature-rich smartwatch with health monitoring','/images/products/smartwatch.png',1,'2026-01-28 09:20:58.0081604');
INSERT INTO products VALUES(4,'Laptop','LAPTOP-001',1,'999.99','High-performance laptop for work and gaming','/images/products/laptop.png',1,'2026-01-28 09:20:58.0081605');
INSERT INTO products VALUES(5,'Running Shoes','SHOE-001',2,'70.0','Comfortable running shoes for all terrains','/images/products/shoes.png',1,'2026-01-28 09:20:58.0081607');
INSERT INTO products VALUES(6,'Green T-Shirt','TSHIRT-001',2,'20.0','Comfortable cotton t-shirt','/images/products/tshirt.png',1,'2026-01-28 09:20:58.008161');
INSERT INTO products VALUES(7,'Sunglasses','SUN-001',3,'60.0','Stylish UV-protection sunglasses','/images/products/sunglasses.png',1,'2026-01-28 09:20:58.0081612');
INSERT INTO products VALUES(8,'Purple Water Bottle','BOTTLE-001',5,'15.0','BPA-free reusable water bottle','/images/products/69033674-26b3-41e0-95ef-b0cbee63af0c_dark-mahadev-hd-5dzy0yidybzw6ar8.jpg',1,'2026-01-28 09:20:58.0081614');
INSERT INTO products VALUES(9,'Face Cream','CREAM-001',4,'25.0','Moisturizing face cream for all skin types','/images/products/cream.png',1,'2026-01-28 09:20:58.0081615');
CREATE TABLE IF NOT EXISTS "users" (

    "user_id" INTEGER NOT NULL CONSTRAINT "PK_users" PRIMARY KEY AUTOINCREMENT,

    "full_name" TEXT NOT NULL,

    "email" TEXT NOT NULL,

    "password_hash" TEXT NOT NULL,

    "role_id" INTEGER NOT NULL,

    "is_active" INTEGER NOT NULL,

    "created_at" TEXT NOT NULL,

    CONSTRAINT "FK_users_roles_role_id" FOREIGN KEY ("role_id") REFERENCES "roles" ("role_id") ON DELETE RESTRICT

);
INSERT INTO users VALUES(1,'Admin User','admin@pos.com','$2a$11$z6EPeNiaM7lG0r4kss.YFO6WIAcRC0TdepiQMAC5dZ.DlthcbnVmS',1,1,'2026-01-28 09:20:57.4937471');
INSERT INTO users VALUES(2,'John Cashier','cashier@pos.com','$2a$11$6sTFiw4foKdKWSpHod1VSe2.Ij5AE1x8ZSw6EwAdQzSv7.CIf5JAq',2,1,'2026-01-28 09:20:57.7848331');
CREATE TABLE IF NOT EXISTS "inventory" (

    "inventory_id" INTEGER NOT NULL CONSTRAINT "PK_inventory" PRIMARY KEY AUTOINCREMENT,

    "product_id" INTEGER NOT NULL,

    "quantity" INTEGER NOT NULL,

    "low_stock_threshold" INTEGER NOT NULL,

    "last_updated" TEXT NOT NULL,

    CONSTRAINT "FK_inventory_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE CASCADE

);
INSERT INTO inventory VALUES(1,1,50,5,'2026-01-28 09:20:58.0535025');
INSERT INTO inventory VALUES(2,2,8,5,'2026-01-28 09:20:58.1096015');
INSERT INTO inventory VALUES(3,3,5,3,'2026-01-28 09:20:58.1146837');
INSERT INTO inventory VALUES(4,4,3,2,'2026-01-28 09:20:58.1219207');
INSERT INTO inventory VALUES(5,5,10,5,'2026-01-28 09:20:58.1277893');
INSERT INTO inventory VALUES(6,6,20,10,'2026-01-28 09:20:58.1359628');
INSERT INTO inventory VALUES(7,7,1,3,'2026-01-28 09:20:58.1462477');
INSERT INTO inventory VALUES(8,8,4,5,'2026-01-30 04:46:25.3451362');
INSERT INTO inventory VALUES(9,9,66,5,'2026-01-28 09:24:49.8561674');
CREATE TABLE IF NOT EXISTS "stock_logs" (

    "log_id" INTEGER NOT NULL CONSTRAINT "PK_stock_logs" PRIMARY KEY AUTOINCREMENT,

    "product_id" INTEGER NOT NULL,

    "change_type" TEXT NOT NULL,

    "quantity" INTEGER NOT NULL,

    "remarks" TEXT NULL,

    "created_at" TEXT NOT NULL,

    CONSTRAINT "FK_stock_logs_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE CASCADE

);
INSERT INTO stock_logs VALUES(1,1,'IN',50,'Initial stock','2026-01-28 09:20:58.070663');
INSERT INTO stock_logs VALUES(2,2,'IN',8,'Initial stock','2026-01-28 09:20:58.1097122');
INSERT INTO stock_logs VALUES(3,3,'IN',5,'Initial stock','2026-01-28 09:20:58.1150616');
INSERT INTO stock_logs VALUES(4,4,'IN',3,'Initial stock','2026-01-28 09:20:58.1223097');
INSERT INTO stock_logs VALUES(5,5,'IN',10,'Initial stock','2026-01-28 09:20:58.1280695');
INSERT INTO stock_logs VALUES(6,6,'IN',20,'Initial stock','2026-01-28 09:20:58.1362147');
INSERT INTO stock_logs VALUES(7,7,'IN',1,'Initial stock','2026-01-28 09:20:58.1464785');
INSERT INTO stock_logs VALUES(8,8,'IN',4,'Initial stock','2026-01-28 09:20:58.1523503');
INSERT INTO stock_logs VALUES(9,9,'IN',15,'Initial stock','2026-01-28 09:20:58.1584349');
INSERT INTO stock_logs VALUES(10,9,'IN',51,'Restocked','2026-01-28 09:24:49.8562628');
CREATE TABLE IF NOT EXISTS "bills" (

    "bill_id" INTEGER NOT NULL CONSTRAINT "PK_bills" PRIMARY KEY AUTOINCREMENT,

    "bill_number" TEXT NOT NULL,

    "user_id" INTEGER NOT NULL,

    "subtotal" TEXT NOT NULL,

    "tax" TEXT NOT NULL,

    "total" TEXT NOT NULL,

    "created_at" TEXT NOT NULL,

    CONSTRAINT "FK_bills_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("user_id") ON DELETE RESTRICT

);
CREATE TABLE IF NOT EXISTS "bill_items" (

    "bill_item_id" INTEGER NOT NULL CONSTRAINT "PK_bill_items" PRIMARY KEY AUTOINCREMENT,

    "bill_id" INTEGER NOT NULL,

    "product_id" INTEGER NOT NULL,

    "price" TEXT NOT NULL,

    "quantity" INTEGER NOT NULL,

    "total" TEXT NOT NULL,

    CONSTRAINT "FK_bill_items_bills_bill_id" FOREIGN KEY ("bill_id") REFERENCES "bills" ("bill_id") ON DELETE CASCADE,

    CONSTRAINT "FK_bill_items_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("product_id") ON DELETE RESTRICT

);
CREATE TABLE IF NOT EXISTS "payments" (

    "payment_id" INTEGER NOT NULL CONSTRAINT "PK_payments" PRIMARY KEY AUTOINCREMENT,

    "bill_id" INTEGER NOT NULL,

    "payment_method" TEXT NOT NULL,

    "amount" TEXT NOT NULL,

    "payment_status" TEXT NOT NULL,

    "payment_date" TEXT NOT NULL,

    CONSTRAINT "FK_payments_bills_bill_id" FOREIGN KEY ("bill_id") REFERENCES "bills" ("bill_id") ON DELETE CASCADE

);
DELETE FROM sqlite_sequence;
INSERT INTO sqlite_sequence VALUES('roles',2);
INSERT INTO sqlite_sequence VALUES('users',2);
INSERT INTO sqlite_sequence VALUES('categories',5);
INSERT INTO sqlite_sequence VALUES('products',9);
INSERT INTO sqlite_sequence VALUES('inventory',9);
INSERT INTO sqlite_sequence VALUES('stock_logs',10);
CREATE INDEX "IX_bill_items_bill_id" ON "bill_items" ("bill_id");
CREATE INDEX "IX_bill_items_product_id" ON "bill_items" ("product_id");
CREATE UNIQUE INDEX "IX_bills_bill_number" ON "bills" ("bill_number");
CREATE INDEX "IX_bills_user_id" ON "bills" ("user_id");
CREATE UNIQUE INDEX "IX_categories_category_name" ON "categories" ("category_name");
CREATE UNIQUE INDEX "IX_inventory_product_id" ON "inventory" ("product_id");
CREATE UNIQUE INDEX "IX_payments_bill_id" ON "payments" ("bill_id");
CREATE INDEX "IX_products_category_id" ON "products" ("category_id");
CREATE UNIQUE INDEX "IX_products_sku" ON "products" ("sku");
CREATE UNIQUE INDEX "IX_roles_role_name" ON "roles" ("role_name");
CREATE INDEX "IX_stock_logs_product_id" ON "stock_logs" ("product_id");
CREATE UNIQUE INDEX "IX_users_email" ON "users" ("email");
CREATE INDEX "IX_users_role_id" ON "users" ("role_id");
COMMIT;
