using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;

namespace pos_billing_system.Services
{
    public class BillingService(PosDbContext context, IInventoryService inventoryService) : IBillingService
    {
        private readonly PosDbContext _context = context;
        private readonly IInventoryService _inventoryService = inventoryService;

        public async Task<Bill> CreateBillAsync(CartViewModel cart, int userId, string paymentMethod, decimal paidAmount, int? customerId = null, string? transactionId = null)
        {
            // 1. Strict Sanitization
            if (customerId.HasValue && customerId <= 0) customerId = null;

            // 2. Validate BNPL / Partial Payment Rules
            decimal balance = cart.Total - paidAmount;
            bool isPartialOrBnpl = balance > 0;

            if (isPartialOrBnpl && customerId == null)
            {
                throw new InvalidOperationException("Customer selection is mandatory for BNPL or Partial Payments (Credit).");
            }

            // 3. Verify Customer Existence (Double Check) to avoid FK Crash
            if (customerId.HasValue)
            {
                 var customerExists = await _context.Customers.AnyAsync(c => c.CustomerId == customerId.Value);
                 if (!customerExists)
                 {
                     if (isPartialOrBnpl) 
                        throw new InvalidOperationException($"Customer with ID {customerId} does not exist. Cannot process credit.");
                     
                     // For full payment, we can proceed without customer tracking if the ID was bad
                     customerId = null; 
                 }
            }

            
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Create bill
                var bill = new Bill
                {
                    BillNumber = await GenerateBillNumberAsync(),
                    UserId = userId,
                    CustomerId = customerId,
                    Subtotal = cart.Subtotal,
                    Discount = cart.DiscountAmount,
                    Tax = cart.Tax,
                    Total = cart.Total,
                    PaidAmount = paidAmount,
                    Balance = balance,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Bills.Add(bill);
                await _context.SaveChangesAsync();

                // Increment PromoCode usage count
                if (!string.IsNullOrEmpty(cart.DiscountCode) && cart.DiscountCode != "MANUAL")
                {
                    var promo = await _context.PromoCodes.FirstOrDefaultAsync(p => p.Code == cart.DiscountCode);
                    if (promo != null)
                    {
                        promo.UsageCount++;
                    }
                }

                // Create bill items & Deduct Stock
                foreach (var item in cart.Items)
                {
                    var billItem = new BillItem
                    {
                        BillId = bill.BillId,
                        ProductId = item.ProductId,
                        Price = item.Price,
                        Quantity = item.Quantity,
                        Total = item.Total
                    };
                    _context.BillItems.Add(billItem);

                    await _inventoryService.DeductStockAsync(
                        item.ProductId,
                        item.Quantity,
                        $"Sold - Bill #{bill.BillNumber}");
                }

                // Create Payment Record
                // Logic: If Partial, we record the amount PAID (e.g., via Cash). 
                // The remaining is just implied by Bill Balance.
                var paymentStatus = (balance <= 0) ? PaymentStatuses.Completed : PaymentStatuses.Pending;

                var payment = new Payment
                {
                    // BillId is set automatically when added to collection
                    PaymentMethod = paymentMethod, // e.g. "Cash", "UPI", or "BNPL" (if 0 paid)
                    Amount = paidAmount,
                    PaymentStatus = paymentStatus,
                    PaymentDate = DateTime.UtcNow,
                    TransactionId = transactionId
                };
                bill.Payments.Add(payment);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return bill;
            }
            catch (DbUpdateException dbEx)
            {
                await transaction.RollbackAsync();
                
                // Check for Foreign Key violation (Postgres code 23503)
                if (dbEx.InnerException != null && dbEx.InnerException.Message.Contains("23503"))
                {
                     var msg = dbEx.InnerException.Message;
                     if (msg.Contains("bills_customer_id_fkey") || msg.Contains("fk_bills_customers"))
                     {
                         throw new Exception("Database Error: The selected Customer does not exist. Please refresh and try again.");
                     }
                     if (msg.Contains("bills_user_id_fkey"))
                     {
                         throw new Exception("Session Error: Your user ID is invalid. Please logout and login again.");
                     }
                     throw new Exception("Database Constraint Error: " + msg);
                }
                throw; // Rethrow other DB errors
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Bill?> GetBillByIdAsync(int billId)
        {
            return await _context.Bills
                .Include(b => b.BillItems)
                .ThenInclude(bi => bi.Product)
                .Include(b => b.Payments)
                .Include(b => b.User)
                    .ThenInclude(u => u.Store)
                .Include(b => b.Customer)
                .FirstOrDefaultAsync(b => b.BillId == billId);
        }

        public async Task<Bill?> GetBillByNumberAsync(string billNumber)
        {
            return await _context.Bills
                .Include(b => b.BillItems)
                .ThenInclude(bi => bi.Product)
                .Include(b => b.Payments)
                .Include(b => b.User)
                    .ThenInclude(u => u.Store)
                .Include(b => b.Customer)
                .FirstOrDefaultAsync(b => b.BillNumber == billNumber);
        }

        public async Task<List<Bill>> GetBillsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Bills
                .Include(b => b.BillItems)
                .Include(b => b.Payments)
                .Include(b => b.User)
                .Where(b => b.CreatedAt >= startDate && b.CreatedAt <= endDate)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Bill>> GetBillsByUserAsync(int userId)
        {
            return await _context.Bills
                .Include(b => b.BillItems)
                .Include(b => b.Payments)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<string> GenerateBillNumberAsync()
        {
            var today = DateTime.UtcNow;
            var prefix = $"INV-{today:yyyyMMdd}";
            
            // Get the last bill created *today* to ensure sequence is correct for the day
            var lastBill = await _context.Bills
                .Where(b => b.BillNumber.StartsWith(prefix))
                .OrderByDescending(b => b.BillNumber)
                .FirstOrDefaultAsync();

            int sequence = 1;
            if (lastBill != null)
            {
                var parts = lastBill.BillNumber.Split('-');
                if (parts.Length > 0)
                {
                    if (int.TryParse(parts.Last(), out int lastNum))
                    {
                        sequence = lastNum + 1;
                    }
                }
            }

            return $"{prefix}-{sequence:D4}";
        }

        public async Task<Store?> GetStoreByUserIdAsync(int userId)
        {
            var user = await _context.Users
                .Include(u => u.Store)
                .FirstOrDefaultAsync(u => u.UserId == userId);
            
            return user?.Store;
        }

        // GenerateUpiQrCode removed

        public async Task<Bill> SettleBillAsync(int billId, decimal amount, string paymentMethod, string? transactionId = null)
        {
            var bill = await _context.Bills
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BillId == billId) 
                ?? throw new KeyNotFoundException("Bill not found");

            if (amount <= 0) throw new ArgumentException("Amount must be greater than zero");
            if (amount > bill.Balance) throw new InvalidOperationException($"Amount exceeds balance. Current Balance: {bill.Balance}");

            // Create Payment
            var payment = new Payment
            {
                // BillId auto set
                PaymentMethod = paymentMethod,
                Amount = amount,
                PaymentStatus = PaymentStatuses.Completed,
                PaymentDate = DateTime.UtcNow,
                TransactionId = transactionId
            };
            bill.Payments.Add(payment);

            // Update Bill Stats
            bill.PaidAmount += amount;
            bill.Balance -= amount;

            await _context.SaveChangesAsync();
            return bill;
        }
    }
}
