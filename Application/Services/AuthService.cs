using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.Storage;

namespace deepbone_backend.Application.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;
    private readonly IFileStorageService _fileStorage;

    public AuthService(ApplicationDbContext context, IConfiguration configuration, ILogger<AuthService> logger, IFileStorageService fileStorage)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _fileStorage = fileStorage;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginDto loginDto)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == loginDto.Email && u.IsActive);

        if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password");
        }
        
        // Check if doctor is verified
        if (user.Role == "Doctor" && !user.IsVerified)
        {
            throw new UnauthorizedAccessException("Doctor account pending verification");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var userDto = MapToUserDto(user);
        var token = GenerateJwtToken(userDto);
        var expiresAt = DateTime.UtcNow.AddHours(Convert.ToDouble(_configuration["Jwt:ExpiryInHours"]));

        return new LoginResponseDto
        {
            Token = token,
            RefreshToken = GenerateRefreshToken(),
            User = userDto,
            ExpiresAt = expiresAt
        };
    }

    public async Task<UserDto> RegisterAsync(RegisterDto registerDto)
    {
        if (await _context.Users.AnyAsync(u => u.Email == registerDto.Email))
        {
            throw new InvalidOperationException("User with this email already exists");
        }

        var user = new User
        {
            Email = registerDto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
            FirstName = registerDto.FirstName,
            LastName = registerDto.LastName,
            Role = registerDto.Role,
            IsVerified = registerDto.Role != "Doctor" // Auto-verify non-doctors
        };

        // Handle license file upload for doctors
        if (registerDto.Role == "Doctor" && registerDto.LicenseFile != null)
        {
            var licenseUrl = await _fileStorage.SaveFileAsync(registerDto.LicenseFile, "licenses");
            user.LicenseUrl = licenseUrl;
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // If registering as doctor, create doctor profile
        if (registerDto.Role == "Doctor" && !string.IsNullOrEmpty(registerDto.LicenseNumber))
        {
            var doctor = new Doctor
            {
                UserId = user.Id,
                LicenseNumber = registerDto.LicenseNumber,
                Specialization = registerDto.Specialization ?? "",
                Hospital = registerDto.Hospital ?? "",
                Department = registerDto.Department ?? "",
                YearsOfExperience = registerDto.YearsOfExperience ?? 0
            };

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
        }

        return MapToUserDto(user);
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
        {
            return false;
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        return user != null ? MapToUserDto(user) : null;
    }

    public async Task<UserDto?> GetUserByEmailAsync(string email)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        return user != null ? MapToUserDto(user) : null;
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);

            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public string GenerateJwtToken(UserDto user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(Convert.ToDouble(_configuration["Jwt:ExpiryInHours"])),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    private static UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            IsActive = user.IsActive
        };
    }

    public async Task<bool> VerifyDoctorAsync(Guid doctorId)
    {
        var user = await _context.Users.FindAsync(doctorId);
        if (user == null || user.Role != "Doctor") return false;

        user.IsVerified = true;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<UserDto>> GetPendingDoctorsAsync()
    {
        var pendingDoctors = await _context.Users
            .Where(u => u.Role == "Doctor" && !u.IsVerified)
            .ToListAsync();

        return pendingDoctors.Select(MapToUserDto).ToList();
    }
}