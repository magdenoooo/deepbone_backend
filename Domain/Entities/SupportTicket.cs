using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class SupportTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string TicketNumber { get; set; } = string.Empty;
    
    [Required]
    public string Subject { get; set; } = string.Empty;
    
    [Required]
    public string Description { get; set; } = string.Empty;
    
    public string Category { get; set; } = "General"; // General, Technical, Billing, Feature Request
    
    public string Priority { get; set; } = "Normal"; // Low, Normal, High, Critical
    
    public string Status { get; set; } = "Open"; // Open, InProgress, Resolved, Closed
    
    public string? Resolution { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? ResolvedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    // Foreign keys
    public Guid UserId { get; set; }
    public Guid? AssignedToId { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual User? AssignedTo { get; set; }
}