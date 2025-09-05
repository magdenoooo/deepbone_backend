namespace deepbone_backend.Application.DTOs;

public class AnalysisResultDto
{
    public Guid Id { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public decimal ConfidenceScore { get; set; }
    public string Recommendations { get; set; } = string.Empty;
    public string UrgencyLevel { get; set; } = string.Empty;
    public string? ReportUrl { get; set; }
    public string AIModelVersion { get; set; } = string.Empty;
    public string ProcessingTime { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsReviewed { get; set; }
    public string? DoctorNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid CaseId { get; set; }
}