using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class AnalysisResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string Diagnosis { get; set; } = string.Empty;
    
    public decimal ConfidenceScore { get; set; } // 0.0 to 1.0
    
    public string Recommendations { get; set; } = string.Empty;
    
    public string UrgencyLevel { get; set; } = "Normal"; // Low, Normal, High, Critical
    
    public string? ReportUrl { get; set; }
    
    public string AIModelVersion { get; set; } = string.Empty;
    
    public string ProcessingTime { get; set; } = string.Empty; // Time taken for analysis
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public bool IsReviewed { get; set; } = false;
    
    public string? DoctorNotes { get; set; }
    
    public DateTime? ReviewedAt { get; set; }
    
    // Foreign keys
    public Guid CaseId { get; set; }
    public Guid? ReviewedByDoctorId { get; set; }
    
    // Navigation properties
    public virtual Case Case { get; set; } = null!;
    public virtual Doctor? ReviewedByDoctor { get; set; }
}