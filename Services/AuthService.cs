using Microsoft.EntityFrameworkCore;
using pos_billing_system.Data;
using pos_billing_system.Models;

namespace pos_billing_system.Services
{
    public class AuthService : IAuthService
    {
        private readonly PosDbContext _context;
        private readonly IEmailService _emailService;

        public AuthService(PosDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<User?> ValidateUserAsync(string email, string password)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

            if (user == null)
                return null;

            if (!VerifyPassword(password, user.PasswordHash))
                return null;

            return user;
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<bool> CreateUserAsync(User user, string password)
        {
            // Check if email already exists
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == user.Email.ToLower()))
                return false;

            user.PasswordHash = HashPassword(password);
            user.CreatedAt = DateTime.UtcNow;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateUserAsync(User user)
        {
            var existingUser = await _context.Users.FindAsync(user.UserId);
            if (existingUser == null)
                return false;

            existingUser.FullName = user.FullName;
            existingUser.Email = user.Email;
            existingUser.RoleId = user.RoleId;
            existingUser.IsActive = user.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return false;

            if (!VerifyPassword(currentPassword, user.PasswordHash))
                return false;

            user.PasswordHash = HashPassword(newPassword);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        public string HashPassword(string password)
        {
            // WARNING: Using plain text as per specific user requirement
            return password; 
        }

        public bool VerifyPassword(string password, string hash)
        {
            // WARNING: Comparing plain text as per specific user requirement
            return password == hash;
        }

        public async Task<bool> GenerateOtpAsync(string email)
        {
            var user = await GetUserByEmailAsync(email);
            if (user == null) return false;

            // Generate 6 digit OTP
            var otp = new Random().Next(100000, 999999).ToString();
            
            // Set expiry to 10 minutes from now
            user.OtpCode = otp;
            user.OtpExpiry = DateTime.UtcNow.AddMinutes(10);
            
            await _context.SaveChangesAsync();

            // Send Email
            var subject = "Password Reset OTP - POS Billing System";
            var body = $@"
                <h2>Password Reset Request</h2>
                <p>Hello {user.FullName},</p>
                <p>You requested to reset your password. Your OTP is:</p>
                <h1 style='color: #4285f4; letter-spacing: 5px;'>{otp}</h1>
                <p>This code will expire in 10 minutes.</p>
                <p>If you did not request this, please ignore this email.</p>";

            try 
            {
                await _emailService.SendEmailAsync(email, subject, body);
            }
            catch (Exception ex)
            {
                // Log error but generally return true so user thinks it worked (security)
                // In prod we might want to return false or retry
                Console.WriteLine($"[EMAIL ERROR] {ex.Message}");
                // Fallback for testing if email fails
                Console.WriteLine($"[OTP GENERATED] Email: {email}, OTP: {otp}");
            }

            return true;
        }

        public async Task<bool> VerifyOtpAsync(string email, string otp)
        {
            var user = await GetUserByEmailAsync(email);
            if (user == null) return false;

            if (user.OtpCode == otp && user.OtpExpiry > DateTime.UtcNow)
            {
                return true;
            }

            return false;
        }

        public async Task<bool> ResetPasswordWithOtpAsync(string email, string otp, string newPassword)
        {
            var user = await GetUserByEmailAsync(email);
            if (user == null) return false;

            if (user.OtpCode == otp && user.OtpExpiry > DateTime.UtcNow)
            {
                user.PasswordHash = HashPassword(newPassword);
                user.OtpCode = null; // Clear OTP after successful reset
                user.OtpExpiry = null;
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }
    }
}
