using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pos_billing_system.Models;
using pos_billing_system.Models.ViewModels;
using pos_billing_system.Services;
using Microsoft.EntityFrameworkCore;

namespace pos_billing_system.Controllers
{
    [Authorize]
    public class BillingController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICartService _cartService;
        private readonly IBillingService _billingService;
        private readonly IPdfService _pdfService;
        private readonly Data.PosDbContext _context;

        public BillingController(
            IProductService productService,
            ICartService cartService,
            IBillingService billingService,
            IPdfService pdfService,
            Data.PosDbContext context)
        {
            _productService = productService;
            _cartService = cartService;
            _billingService = billingService;
            _pdfService = pdfService;
            _context = context;
        }

        // ... existing Index and Cart actions ...

        // GetUpiQrCode removed as per Razorpay integration plan

        public async Task<IActionResult> DownloadPdf(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null) return NotFound();

            var pdfBytes = _pdfService.GenerateInvoice(bill);
            return File(pdfBytes, "application/pdf", $"Invoice-{bill.BillNumber}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomer(string mobile)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Phone == mobile);

            if (customer == null) return Json(new { success = false });

            return Json(new { success = true, customer });
        }

        [HttpPost]
        public async Task<IActionResult> CreateCustomer([FromBody] Customer customer)
        {
            if (string.IsNullOrEmpty(customer.Phone) || string.IsNullOrEmpty(customer.Name))
            {
                return Json(new { success = false, message = "Name and Mobile are required" });
            }

            var existing = await _context.Customers.AnyAsync(c => c.Phone == customer.Phone);
            if (existing)
            {
                return Json(new { success = false, message = "Customer already exists" });
            }

            // Ensure CreatedAt is set
            customer.CreatedAt = DateTime.UtcNow;

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return Json(new { success = true, customer });
        }

        // ... existing Checkout/ProcessCheckout ...


        public async Task<IActionResult> Index(string? search, int? categoryId)
        {
            // Get all active products first
            var products = await _productService.GetActiveProductsAsync();
            var categories = await _productService.GetAllCategoriesAsync();

            // Filter products by User's Store (if user belongs to a store)
            // Logic: Show products belonging to the user's store OR global products (StoreId is null)
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null)
            {
               var userId = int.Parse(userIdClaim.Value);
               var userStore = await _billingService.GetStoreByUserIdAsync(userId);
               
               if (userStore != null)
               {
                   products = products.Where(p => p.StoreId == userStore.StoreId || p.StoreId == null).ToList();
               }
            }

            // Note: We are NOT filtering by inventory quantity > 0 anymore, 
            // so that Out of Stock items are visible (but disabled in UI).

            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p =>
                    p.ProductName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.SKU.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value).ToList();
            }

            var cart = _cartService.GetCart();
            
            // Get Store UPI
            if (User.Identity?.IsAuthenticated == true && userIdClaim != null)
            {
                 var userId = int.Parse(userIdClaim.Value);
                 var store = await _billingService.GetStoreByUserIdAsync(userId);
                 if (store != null)
                 {
                      // Priority 1: Store Razorpay Key
                      if (!string.IsNullOrEmpty(store.RazorpayKeyId))
                      {
                          ViewBag.RazorpayKeyId = store.RazorpayKeyId;
                          ViewBag.StoreName = store.StoreName;
                          ViewBag.StoreGst = store.GstNumber;
                          ViewBag.StoreAddress = store.Address;
                      }
                      else
                      {
                          // Priority 2: Manager Razorpay Key
                          var manager = await _context.Users
                             .Include(u => u.Role)
                             .FirstOrDefaultAsync(u => u.StoreId == store.StoreId && u.Role.RoleName == "Manager");
                             
                          if (manager != null && !string.IsNullOrEmpty(manager.RazorpayKeyId))
                          {
                              ViewBag.RazorpayKeyId = manager.RazorpayKeyId;
                              ViewBag.StoreName = store.StoreName; // Keep store name for display
                              ViewBag.StoreGst = store.GstNumber;
                              ViewBag.StoreAddress = store.Address;
                          }
                      }
                 }
            }

            ViewBag.Categories = categories;
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Cart = cart;

            return View(products);
        }

        [HttpPost]
        public IActionResult AddToCart([FromBody] AddToCartRequest request)
        {
            _cartService.AddToCart(request.ProductId, request.Quantity);
            var cart = _cartService.GetCart();
            return Json(new
            {
                success = true,
                cart = new
                {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantity([FromBody] UpdateCartRequest request)
        {
            _cartService.UpdateQuantity(request.ProductId, request.Quantity);
            var cart = _cartService.GetCart();
            return Json(new
            {
                success = true,
                cart = new
                {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        [HttpPost]
        public IActionResult RemoveFromCart([FromBody] int productId)
        {
            _cartService.RemoveFromCart(productId);
            var cart = _cartService.GetCart();
            return Json(new
            {
                success = true,
                cart = new
                {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        [HttpPost]
        public IActionResult ClearCart()
        {
            _cartService.ClearCart();
            return Json(new { success = true });
        }

        [HttpGet]
        public IActionResult GetCart()
        {
            var cart = _cartService.GetCart();
            return Json(new
            {
                items = cart.Items,
                subtotal = cart.Subtotal,
                tax = cart.Tax,
                total = cart.Total,
                totalItems = cart.TotalItems
            });
        }



        [HttpPost]
        public IActionResult ApplyPromoCode([FromBody] string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                 return Json(new { success = false, message = "Please enter a promo code" });
            }

            var result = _cartService.ApplyPromoCode(code.ToUpper());
            if (!result)
            {
                return Json(new { success = false, message = "Invalid or expired promo code" });
            }

            var cart = _cartService.GetCart();
            return Json(new { success = true, 
                message = "Promo code applied!",
                cart = new {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    discountAmount = cart.DiscountAmount,
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        [HttpPost]
        public IActionResult RemovePromoCode()
        {
            _cartService.RemovePromoCode();
            var cart = _cartService.GetCart();
            return Json(new { success = true, 
                 message = "Promo code removed",
                 cart = new {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    discountAmount = cart.DiscountAmount, // 0
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        public IActionResult ApplyManualDiscount([FromBody] ManualDiscountRequest request)
        {
             if (request.Value < 0) return Json(new { success = false, message = "Invalid value" });

             _cartService.ApplyManualDiscount(request.Value, request.IsPercentage);
             var cart = _cartService.GetCart();
             
             return Json(new { success = true, 
                 message = "Discount applied",
                 cart = new {
                    items = cart.Items,
                    subtotal = cart.Subtotal,
                    discountAmount = cart.DiscountAmount,
                    tax = cart.Tax,
                    total = cart.Total,
                    totalItems = cart.TotalItems
                }
            });
        }

        public class ManualDiscountRequest 
        {
            public decimal Value { get; set; }
            public bool IsPercentage { get; set; }
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            var cart = _cartService.GetCart();
            if (!cart.Items.Any())
            {
                TempData["Error"] = "Cart is empty";
                return RedirectToAction(nameof(Index));
            }

            var model = new CheckoutViewModel
            {
                Cart = cart,
                PaymentMethod = PaymentMethods.Cash
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckout(string paymentMethod, int? customerId, decimal? paidAmount, string? razorpayPaymentId, string? razorpayOrderId, string? razorpaySignature)
        {
            try
            {
                var cart = _cartService.GetCart();
                if (!cart.Items.Any())
                {
                    return Json(new { success = false, message = "Cart is empty" });
                }

                if (string.IsNullOrEmpty(paymentMethod))
                {
                    return Json(new { success = false, message = "Payment method is required" });
                }

                Console.WriteLine($"[BillingController] ProcessCheckout received: Method={paymentMethod}, CustomerId={customerId}, Paid={paidAmount}, RzpPaymentId={razorpayPaymentId}");

                // FK Fix: Ensure invalid customer ID is treated as null
                if (customerId.HasValue && customerId <= 0)
                {
                    customerId = null;
                }

                decimal actualPaidAmount = paidAmount ?? cart.Total;

                // Validate Partial Payment / BNPL
                if (actualPaidAmount < cart.Total)
                {
                    // Partial Payment Restriction: Only Admin and Manager can accept partial payments
                    // EXCEPTION: BNPL is allowed for everyone (as it implies credit)
                    bool isBnpl = paymentMethod == "BNPL";

                    if (!User.IsInRole("Admin") && !User.IsInRole("Manager") && !isBnpl)
                    {
                        return Json(new { success = false, message = "Partial payments are restricted to Admins and Managers. Cashiers must collect full payment or use BNPL." });
                    }

                    // If paying less than total, Customer is MANDATORY
                    if (!customerId.HasValue)
                    {
                         return Json(new { success = false, message = "Customer selection is mandatory for Partial Payments (Credit)." });
                    }
                }
                
                // Specific BNPL check (if method is explicitly BNPL, expect 0 or partial payment, but customer is must)
                if (paymentMethod == "BNPL" && !customerId.HasValue)
                {
                    return Json(new { success = false, message = "Customer is required for BNPL payment" });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null)
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                var userId = int.Parse(userIdClaim.Value);

                var bill = await _billingService.CreateBillAsync(cart, userId, paymentMethod, actualPaidAmount, customerId, razorpayPaymentId);
                _cartService.ClearCart();

                Console.WriteLine($"[BillingController] Checkout Success. Bill: {bill.BillNumber}");

                return Json(new
                {
                    success = true,
                    billId = bill.BillId,
                    billNumber = bill.BillNumber,
                    message = "Transaction completed successfully"
                });
            }
            catch (Exception ex)
            {
                // In a real app, inject ILogger and log here
                Console.WriteLine($"Checkout Error: {ex.Message}");
                var innerMessage = ex.InnerException?.Message ?? "No inner exception";
                return Json(new { success = false, message = "Error: " + ex.Message + " | Inner: " + innerMessage });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Invoice(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            return View(bill);
        }

        [HttpGet]
        public async Task<IActionResult> PrintInvoice(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            if (bill.User?.Store != null)
            {
                ViewBag.StoreName = bill.User.Store.StoreName;
                ViewBag.StoreAddress = bill.User.Store.Address;
                ViewBag.StoreGst = bill.User.Store.GstNumber;
            }
            else
            {
                 // Fallback or explicit "Main Store" if needed
                 ViewBag.StoreName = "POS System";
            }

            return View(bill);
        }
        [HttpGet]
        public async Task<IActionResult> GetCustomerHistory(int customerId)
        {
            var bills = await _context.Bills
                .Where(b => b.CustomerId == customerId)
                .OrderByDescending(b => b.CreatedAt)
                .Take(5)
                .Select(b => new 
                {
                    billId = b.BillId,
                    date = b.CreatedAt.ToString("dd MMM yyyy, hh:mm tt"),
                    amount = b.Total,
                    balance = b.Balance,
                    itemCount = b.BillItems.Count,
                    // Join multiple payment methods if any
                    paymentMethod = b.Payments.Any() 
                        ? string.Join(", ", b.Payments.Select(p => p.PaymentMethod)) 
                        : "Unpaid"
                })
                .ToListAsync();

            // Calculate Total Debt
            var totalDebt = await _context.Bills
                .Where(b => b.CustomerId == customerId)
                .SumAsync(b => b.Balance);

            return Json(new { 
                history = bills,
                totalDebt = totalDebt
            });
        }
    }
}
