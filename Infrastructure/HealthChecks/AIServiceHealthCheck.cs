using Microsoft.Extensions.Diagnostics.HealthChecks;
using deepbone_backend.Infrastructure.AI;

namespace deepbone_backend.Infrastructure.HealthChecks;

public class AIServiceHealthCheck : IHealthCheck
{
    private readonly IExternalAIAnalysisService _aiService;
    private readonly ILogger<AIServiceHealthCheck> _logger;

    public AIServiceHealthCheck(IExternalAIAnalysisService aiService, ILogger<AIServiceHealthCheck> logger)
    {
        _aiService = aiService;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var isHealthy = await _aiService.IsHealthyAsync();
            
            if (isHealthy)
            {
                _logger.LogDebug("AI service health check passed");
                return HealthCheckResult.Healthy("AI service is responding");
            }
            else
            {
                _logger.LogWarning("AI service health check failed - service not responding");
                return HealthCheckResult.Unhealthy("AI service is not responding");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI service health check failed with exception");
            return HealthCheckResult.Unhealthy("AI service health check failed", ex);
        }
    }
}