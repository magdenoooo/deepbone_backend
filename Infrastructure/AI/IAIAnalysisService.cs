namespace deepbone_backend.Infrastructure.AI;

public interface IAIAnalysisService
{
    Task<AIAnalysisResult> AnalyzeXRayAsync(string imagePath);
    Task<bool> ValidateImageAsync(string imagePath);
}

public class AIAnalysisResult
{
    public string Diagnosis { get; set; } = string.Empty;
    public decimal ConfidenceScore { get; set; }
    public string Recommendations { get; set; } = string.Empty;
    public string UrgencyLevel { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string ProcessingTime { get; set; } = string.Empty;
}