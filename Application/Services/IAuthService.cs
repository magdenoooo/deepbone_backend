using deepbone_backend.Application.DTOs;

namespace deepbone_backend.Application.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginDto loginDto);
    Task<UserDto> RegisterAsync(RegisterDto registerDto);
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<UserDto?> GetUserByIdAsync(Guid userId);
    Task<UserDto?> GetUserByEmailAsync(string email);
    Task<bool> ValidateTokenAsync(string token);
    string GenerateJwtToken(UserDto user);
    Task<bool> VerifyDoctorAsync(Guid doctorId);
    Task<List<UserDto>> GetPendingDoctorsAsync();
}