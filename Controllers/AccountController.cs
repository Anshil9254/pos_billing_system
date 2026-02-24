using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pos_billing_system.Models.ViewModels;
using pos_billing_system.Services;

namespace pos_billing_system.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // If already logged in, redirect to appropriate dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToRoleDashboard();
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _authService.ValidateUserAsync(model.Email, model.Password);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact administrator.");
                return View(model);
            }

            // Create claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role?.RoleName ?? "Cashier")
            };

            if (user.StoreId.HasValue)
            {
                claims.Add(new Claim("StoreId", user.StoreId.Value.ToString()));
            }

            var claimsIdentity = new ClaimsIdentity(claims, "PosAuth");
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync("PosAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToRoleDashboard();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("PosAuth");
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private IActionResult RedirectToRoleDashboard()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            return role switch
            {
                "Admin" or "Manager" => RedirectToAction("Index", "Dashboard"),
                "Cashier" or "Vendor" => RedirectToAction("Index", "Billing"),
                _ => RedirectToAction("Index", "Dashboard")
            };
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            var user = await _authService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _authService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();

            user.FullName = model.FullName;
            user.Email = model.Email;

            var updated = await _authService.UpdateUserAsync(user);
            if (!updated)
            {
                ModelState.AddModelError(string.Empty, "Failed to update profile. Email might already be in use.");
                return View(model);
            }

            // Handle password change if requested
            if (!string.IsNullOrEmpty(model.OldPassword) && !string.IsNullOrEmpty(model.NewPassword))
            {
                var passwordChanged = await _authService.ChangePasswordAsync(userId, model.OldPassword, model.NewPassword);
                if (!passwordChanged)
                {
                    ModelState.AddModelError("OldPassword", "Incorrect current password or failed to change password.");
                    return View(model);
                }
            }

            TempData["SuccessMessage"] = "Profile updated successfully!";
            return RedirectToAction(nameof(Profile));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.GenerateOtpAsync(model.Email);
            if (result)
            {
                // Redirect to Verify OTP page with Email pre-filled
                return RedirectToAction("VerifyOtp", new { email = model.Email });
            }

            // Don't reveal if email exists or not for security, but for now we follow user requirement
            // If we want to be secure we should say "If the email exists..."
            // But here let's be explicit if it failed (likely email not found)
            ModelState.AddModelError(string.Empty, "Email address not found.");
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult VerifyOtp(string email)
        {
            return View(new VerifyOtpViewModel { Email = email });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var isValid = await _authService.VerifyOtpAsync(model.Email, model.Otp);
            if (isValid)
            {
                return RedirectToAction("ResetPassword", new { email = model.Email, otp = model.Otp });
            }

            ModelState.AddModelError(string.Empty, "Invalid or expired OTP.");
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string email, string otp)
        {
            return View(new ResetPasswordViewModel { Email = email, Otp = otp });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.ResetPasswordWithOtpAsync(model.Email, model.Otp, model.NewPassword);
            if (result)
            {
                TempData["SuccessMessage"] = "Password has been reset successfully. Please login.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError(string.Empty, "Failed to reset password. OTP may have expired.");
            return View(model);
        }
    }
}
