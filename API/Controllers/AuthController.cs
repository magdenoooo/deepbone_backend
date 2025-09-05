using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Application.Services;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;
    private readonly IPasswordResetService _passwordResetService;

    public AuthController(IAuthService authService, ILogger<AuthController> logger, IPasswordResetService passwordResetService)
    {
        _authService = authService;
        _logger = logger;
        _passwordResetService = passwordResetService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromForm] RegisterDto registerDto)
    {
        try
        {
            var user = await _authService.RegisterAsync(registerDto);
            _logger.LogInformation("User registered successfully: {Email}", registerDto.Email);
            return Ok(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering user: {Email}", registerDto.Email);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginDto loginDto)
    {
        try
        {
            var response = await _authService.LoginAsync(loginDto);
            _logger.LogInformation("User logged in successfully: {Email}", loginDto.Email);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Login attempt failed for email: {Email}", loginDto.Email);
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for email: {Email}", loginDto.Email);
            return BadRequest(new { message = "An error occurred during login" });
        }
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult> ChangePassword(ChangePasswordDto changePasswordDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _authService.ChangePasswordAsync(userId, changePasswordDto.CurrentPassword, changePasswordDto.NewPassword);
            
            if (!success)
            {
                return BadRequest(new { message = "Current password is incorrect" });
            }

            return Ok(new { message = "Password changed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while changing password" });
        }
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<ActionResult<UserDto>> GetProfile()
    {
        try
        {
            var userId = GetCurrentUserId();
            var user = await _authService.GetUserByIdAsync(userId);
            
            if (user == null)
            {
                return NotFound();
            }

            return Ok(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user profile: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving profile" });
        }
    }

    [HttpPost("validate-token")]
    public async Task<ActionResult> ValidateToken(ValidateTokenDto validateTokenDto)
    {
        try
        {
            var isValid = await _authService.ValidateTokenAsync(validateTokenDto.Token);
            return Ok(new { isValid });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating token");
            return BadRequest(new { message = "Error validating token", isValid = false });
        }
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto forgotPasswordDto)
    {
        try
        {
            await _passwordResetService.SendPasswordResetEmailAsync(forgotPasswordDto.Email);
            return Ok(new { message = "If an account with that email exists, a password reset link has been sent." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing forgot password request");
            return BadRequest(new { message = "An error occurred while processing your request" });
        }
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordDto resetPasswordDto)
    {
        try
        {
            var success = await _passwordResetService.ResetPasswordAsync(resetPasswordDto.Token, resetPasswordDto.NewPassword);
            
            if (!success)
            {
                return BadRequest(new { message = "Invalid or expired reset token" });
            }

            return Ok(new { message = "Password reset successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting password");
            return BadRequest(new { message = "An error occurred while resetting password" });
        }
    }

    [HttpPost("verify-doctor/{doctorId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> VerifyDoctor(Guid doctorId)
    {
        try
        {
            var success = await _authService.VerifyDoctorAsync(doctorId);
            
            if (!success)
            {
                return NotFound(new { message = "Doctor not found" });
            }

            return Ok(new { message = "Doctor verified successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying doctor: {DoctorId}", doctorId);
            return BadRequest(new { message = "An error occurred while verifying doctor" });
        }
    }

    [HttpGet("pending-doctors")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<UserDto>>> GetPendingDoctors()
    {
        try
        {
            var pendingDoctors = await _authService.GetPendingDoctorsAsync();
            return Ok(pendingDoctors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending doctors");
            return BadRequest(new { message = "An error occurred while retrieving pending doctors" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}

public class ChangePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ValidateTokenDto
{
    public string Token { get; set; } = string.Empty;
}

public class ForgotPasswordDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    [Required]
    public string Token { get; set; } = string.Empty;
    
    [Required]
    [MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
}