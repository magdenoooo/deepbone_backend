using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Application.DTOs;

public class RegisterDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;
    
    [Required]
    public string FirstName { get; set; } = string.Empty;
    
    [Required]
    public string LastName { get; set; } = string.Empty;
    
    public string Role { get; set; } = "User";
    
    // Doctor-specific information
    public string? LicenseNumber { get; set; }
    public string? Specialization { get; set; }
    public string? Hospital { get; set; }
    public string? Department { get; set; }
    public int? YearsOfExperience { get; set; }
    public IFormFile? LicenseFile { get; set; }
}

public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; }
}