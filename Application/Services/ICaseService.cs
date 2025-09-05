using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.Application.Services;

public interface ICaseService
{
    Task<CaseDto> CreateCaseAsync(CreateCaseDto createCaseDto, Guid userId);
    Task<CaseDto?> GetCaseByIdAsync(Guid caseId, Guid userId);
    Task<List<CaseDto>> GetUserCasesAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<List<CaseDto>> GetAllCasesAsync(int page = 1, int pageSize = 10);
    Task<bool> UpdateCaseStatusAsync(Guid caseId, string status);
    Task<bool> DeleteCaseAsync(Guid caseId, Guid userId);
    Task<AnalysisResultDto> ProcessXRayAnalysisAsync(Guid caseId);
    Task<byte[]> GetReportAsync(string reportPath);
}