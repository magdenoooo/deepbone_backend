using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Application.DTOs;

public class AIAnalysisRequestDto
{
    [Required]
    public IFormFile Image { get; set; } = null!;
    
    public Guid? CaseId { get; set; }
}

public class AIAnalysisResponseDto
{
    public string Diagnosis { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Recommendations { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
}

public class AnalysisUploadResponseDto
{
    public Guid CaseId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Recommendations { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}

public class AnalysisJobDto
{
    public Guid CaseId { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}