using deepbone_backend.Application.DTOs;

namespace deepbone_backend.Infrastructure.AI;

public interface IExternalAIAnalysisService
{
    Task<AIAnalysisResponseDto> AnalyzeImageAsync(IFormFile file);
    Task<bool> IsHealthyAsync();
}