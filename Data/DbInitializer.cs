using Microsoft.EntityFrameworkCore;
using pos_billing_system.Models;
using System.Linq;

namespace pos_billing_system.Data
{
    public static class DbInitializer
    {
        public static void Initialize(PosDbContext context)
        {
            context.Database.EnsureCreated(); // Ensure schema exists

            if (context.Users.Any())
            {
                return;   // DB has been seeded
            }

            // 1. Roles
            var roles = new Role[]
            {
                new Role { RoleName = "Admin", Description = "System Administrator" },
                new Role { RoleName = "Manager", Description = "Store Manager" },
                new Role { RoleName = "Cashier", Description = "Process Bills and Payments" }
            };
            foreach (var r in roles)
            {
                context.Roles.Add(r);
            }
            context.SaveChanges();

            // 2. Stores
            var stores = new Store[]
            {
               // new Store { StoreName = "Main Street Store", Address = "123 Main St", ContactNumber = "9998887771", UpiId = "store1@upi", IsActive = true, CreatedAt = DateTime.UtcNow },
               // new Store { StoreName = "City Center Mall", Address = "456 Market Rd", ContactNumber = "9998887772", UpiId = "store2@upi", IsActive = true, CreatedAt = DateTime.UtcNow }
            };
            foreach (var s in stores)
            {
                context.Stores.Add(s);
            }
            context.SaveChanges();

            var adminRole = context.Roles.First(r => r.RoleName == "Admin");
            var managerRole = context.Roles.First(r => r.RoleName == "Manager");
            var cashierRole = context.Roles.First(r => r.RoleName == "Cashier");

            var store1 = context.Stores.First(s => s.StoreName == "Main Street Store");
            var store2 = context.Stores.First(s => s.StoreName == "City Center Mall");

            // 3. Users
            var users = new User[]
            {
                // SuperAdmin
                new User
                {
                    FullName = "Super Admin",
                    Email = "admin@pos.com",
                    PasswordHash = "admin123", // Plain text
                    RoleId = adminRole.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Store 1 Manager
                new User
                {
                    FullName = "Manager Store A",
                    Email = "manager@storea.com",
                    PasswordHash = "manager123", // Plain text
                    RoleId = managerRole.RoleId,
                    StoreId = store1.StoreId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Store 2 Manager
                new User
                {
                    FullName = "Manager Store B",
                    Email = "manager@storeb.com",
                    PasswordHash = "manager123", // Plain text
                    RoleId = managerRole.RoleId,
                    StoreId = store2.StoreId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Store 1 Cashier
                new User
                {
                    FullName = "Cashier Store A",
                    Email = "cashier@storea.com",
                    PasswordHash = "cashier123", // Plain text
                    RoleId = cashierRole.RoleId,
                    StoreId = store1.StoreId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Store 2 Cashier
                new User
                {
                    FullName = "Cashier Store B",
                    Email = "cashier@storeb.com",
                    PasswordHash = "cashier123", // Plain text
                    RoleId = cashierRole.RoleId,
                    StoreId = store2.StoreId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };
            foreach (var u in users)
            {
                context.Users.Add(u);
            }
            context.SaveChanges();

            // 4. Categories
            var categories = new Category[]
            {
                new Category { CategoryName = "Electronics", Description = "Gadgets and devices", CreatedAt = DateTime.UtcNow },
                new Category { CategoryName = "Groceries", Description = "Daily essentials", CreatedAt = DateTime.UtcNow },
                new Category { CategoryName = "Clothing", Description = "Apparel", CreatedAt = DateTime.UtcNow }
            };
            foreach (var c in categories)
            {
                context.Categories.Add(c);
            }
            context.SaveChanges();

            var electronics = context.Categories.First(c => c.CategoryName == "Electronics");
            var groceries = context.Categories.First(c => c.CategoryName == "Groceries");

            // 5. Products & Inventory
            // Store 1 Products
            var products = new List<Product>
            {
                new Product
                {
                    ProductName = "Smartphone X",
                    SKU = "PH-001",
                    CategoryId = electronics.CategoryId,
                    StoreId = store1.StoreId,
                    Price = 15000,
                    Description = "Latest model",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    Inventory = new Inventory { Quantity = 50, LowStockThreshold = 5, LastUpdated = DateTime.UtcNow }
                },
                new Product
                {
                    ProductName = "Rice 5kg",
                    SKU = "GR-001",
                    CategoryId = groceries.CategoryId,
                    StoreId = store1.StoreId,
                    Price = 450,
                    Description = "Basmati Rice",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    Inventory = new Inventory { Quantity = 100, LowStockThreshold = 10, LastUpdated = DateTime.UtcNow }
                },
                // Store 2 Products
                 new Product
                {
                    ProductName = "Laptop Pro",
                    SKU = "LP-001",
                    CategoryId = electronics.CategoryId,
                    StoreId = store2.StoreId,
                    Price = 55000,
                    Description = "High performance",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    Inventory = new Inventory { Quantity = 20, LowStockThreshold = 2, LastUpdated = DateTime.UtcNow }
                }
            };

            foreach (var p in products)
            {
                context.Products.Add(p);
            }
            context.SaveChanges();
        }
    }
}
