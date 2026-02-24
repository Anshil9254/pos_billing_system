using pos_billing_system.Models;

namespace pos_billing_system.Services
{
    public interface IAuthService
    {
        Task<User?> ValidateUserAsync(string email, string password);
        Task<User?> GetUserByIdAsync(int userId);
        Task<User?> GetUserByEmailAsync(string email);
        Task<bool> CreateUserAsync(User user, string password);
        Task<bool> UpdateUserAsync(User user);
        Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
        Task<List<User>> GetAllUsersAsync();
        string HashPassword(string password);
        bool VerifyPassword(string password, string hash);
        Task<bool> GenerateOtpAsync(string email);
        Task<bool> VerifyOtpAsync(string email, string otp);
        Task<bool> ResetPasswordWithOtpAsync(string email, string otp, string newPassword);
    }
}
