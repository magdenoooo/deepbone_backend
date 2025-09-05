using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class Case
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string CaseNumber { get; set; } = string.Empty;
    
    [Required]
    public string Title { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    [Required]
    public string ImagePath { get; set; } = string.Empty;
    
    public string ImageFileName { get; set; } = string.Empty;
    
    public long ImageSize { get; set; }
    
    public string? EncryptedImagePath { get; set; }
    
    public string Status { get; set; } = "Pending"; // Pending, Processing, Completed, Failed
    
    public string Priority { get; set; } = "Normal"; // Low, Normal, High, Critical
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? CompletedAt { get; set; }
    
    // Foreign keys
    public Guid UserId { get; set; }
    public Guid? ReviewedByDoctorId { get; set; }
    public Guid? PatientInfoId { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Doctor? ReviewedByDoctor { get; set; }
    public virtual PatientInfo? PatientInfo { get; set; }
    public virtual ICollection<AnalysisResult> AnalysisResults { get; set; } = new List<AnalysisResult>();
}