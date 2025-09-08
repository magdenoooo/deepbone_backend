namespace deepbone_backend.Infrastructure.Configuration;

public class AIConfiguration
{
    public const string SectionName = "AI";
    
    public string Url { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string AuthType { get; set; } = "ApiKey"; // ApiKey or Bearer
    public int TimeoutSeconds { get; set; } = 30;
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024; // 10MB
    public int MaxRetryAttempts { get; set; } = 3;
    public int CircuitBreakerThreshold { get; set; } = 5;
    public int CircuitBreakerDurationMinutes { get; set; } = 1;
}