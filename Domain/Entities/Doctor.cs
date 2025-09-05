using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class Doctor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string LicenseNumber { get; set; } = string.Empty;
    
    [Required]
    public string Specialization { get; set; } = string.Empty;
    
    [Required]
    public string Hospital { get; set; } = string.Empty;
    
    public string Department { get; set; } = string.Empty;
    
    public int YearsOfExperience { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public bool IsVerified { get; set; } = false;
    
    // Foreign key to User
    public Guid UserId { get; set; }
    public virtual User User { get; set; } = null!;
    
    // Navigation properties
    public virtual ICollection<Case> ReviewedCases { get; set; } = new List<Case>();
}