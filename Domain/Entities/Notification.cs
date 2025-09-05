using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    public string Message { get; set; } = string.Empty;
    
    public string Type { get; set; } = "Info"; // Info, Success, Warning, Error
    
    public string Category { get; set; } = "General"; // General, CaseUpdate, SystemAlert, Marketing
    
    public bool IsRead { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? ReadAt { get; set; }
    
    public string? ActionUrl { get; set; }
    
    public string? RelatedEntityId { get; set; }
    
    // Foreign key
    public Guid UserId { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
}