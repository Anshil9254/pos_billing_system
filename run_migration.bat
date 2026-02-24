@echo off
set PGPASSWORD=1234567890
"C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d pos_billing_db -f c:/ASP.NET/POS/mvc/pos_billing_system/sql/update_razorpay.sql
