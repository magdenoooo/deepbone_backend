using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.AI;

namespace deepbone_backend.Infrastructure.AI;

public interface IPdfReportService
{
    Task<string> GenerateReportAsync(Case caseEntity, AIAnalysisResult analysisResult);
    Task<byte[]> GetReportAsync(string reportPath);
}