using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using BCrypt.Net;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.External;

namespace deepbone_backend.Application.Services;

public class PasswordResetService : IPasswordResetService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<PasswordResetService> _logger;
    private readonly Dictionary<string, (Guid UserId, DateTime Expiry)> _resetTokens = new();

    public PasswordResetService(ApplicationDbContext context, IEmailService emailService, ILogger<PasswordResetService> logger)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<bool> SendPasswordResetEmailAsync(string email)
    {
        try
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user == null)
            {
                // Don't reveal if email exists for security
                return true;
            }

            var token = GenerateResetToken();
            _resetTokens[token] = (user.Id, DateTime.UtcNow.AddHours(1)); // 1 hour expiry

            var resetLink = $"https://yourfrontend.com/reset-password?token={token}";
            var emailBody = $"Click the following link to reset your password: {resetLink}";

            await _emailService.SendEmailAsync(email, "Password Reset Request", emailBody);
            
            _logger.LogInformation("Password reset email sent to: {Email}", email);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending password reset email to: {Email}", email);
            return false;
        }
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword)
    {
        try
        {
            if (!_resetTokens.TryGetValue(token, out var tokenData) || tokenData.Expiry < DateTime.UtcNow)
            {
                return false;
            }

            var user = await _context.Users.FindAsync(tokenData.UserId);
            if (user == null) return false;

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            _resetTokens.Remove(token);
            
            _logger.LogInformation("Password reset successfully for user: {UserId}", user.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting password with token: {Token}", token);
            return false;
        }
    }

    public async Task<bool> ValidateResetTokenAsync(string token)
    {
        await Task.CompletedTask;
        return _resetTokens.TryGetValue(token, out var tokenData) && tokenData.Expiry >= DateTime.UtcNow;
    }

    private static string GenerateResetToken()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}