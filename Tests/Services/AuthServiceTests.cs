using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using deepbone_backend.Application.Services;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.Storage;

namespace deepbone_backend.Tests.Services;

public class AuthServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-key-that-is-long-enough-for-jwt-signing-requirements",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpiryInHours"] = "24"
            })
            .Build();

        var logger = new LoggerFactory().CreateLogger<AuthService>();
        var mockFileStorage = new Mock<IFileStorageService>();
        var fileStorage = mockFileStorage.Object;

        _authService = new AuthService(_context, configuration, logger, fileStorage);
    }

    [Fact]
    public async Task RegisterAsync_ShouldCreateUser_WhenValidData()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Email = "test@example.com",
            Password = "password123",
            FirstName = "John",
            LastName = "Doe",
            Role = "User"
        };

        // Act
        var result = await _authService.RegisterAsync(registerDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(registerDto.Email, result.Email);
        Assert.Equal(registerDto.FirstName, result.FirstName);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnToken_WhenValidCredentials()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Email = "test@example.com",
            Password = "password123",
            FirstName = "John",
            LastName = "Doe",
            Role = "User"
        };

        await _authService.RegisterAsync(registerDto);

        var loginDto = new LoginDto
        {
            Email = "test@example.com",
            Password = "password123"
        };

        // Act
        var result = await _authService.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
        Assert.Equal(registerDto.Email, result.User.Email);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}