using Microsoft.EntityFrameworkCore;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.Storage;
using deepbone_backend.Infrastructure.AI;

namespace deepbone_backend.Application.Services;

public class CaseService : ICaseService
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<CaseService> _logger;
    private readonly IAIAnalysisService _aiAnalysis;
    private readonly IPdfReportService _pdfReport;

    public CaseService(ApplicationDbContext context, IFileStorageService fileStorage, ILogger<CaseService> logger, IAIAnalysisService aiAnalysis, IPdfReportService pdfReport)
    {
        _context = context;
        _fileStorage = fileStorage;
        _logger = logger;
        _aiAnalysis = aiAnalysis;
        _pdfReport = pdfReport;
    }

    public async Task<CaseDto> CreateCaseAsync(CreateCaseDto createCaseDto, Guid userId)
    {
        try
        {
            var caseNumber = GenerateCaseNumber();
            var imagePath = await _fileStorage.SaveFileAsync(createCaseDto.ImageFile, "xray-images");

            var caseEntity = new Case
            {
                CaseNumber = caseNumber,
                Title = createCaseDto.Title,
                Description = createCaseDto.Description,
                ImagePath = imagePath,
                ImageFileName = createCaseDto.ImageFile.FileName,
                ImageSize = createCaseDto.ImageFile.Length,
                Priority = createCaseDto.Priority,
                UserId = userId,
                Status = "Pending"
            };

            // Create patient info if provided
            if (!string.IsNullOrEmpty(createCaseDto.AgeGroup))
            {
                var patientInfo = new PatientInfo
                {
                    PatientId = createCaseDto.PatientId ?? Guid.NewGuid().ToString(),
                    AgeGroup = createCaseDto.AgeGroup,
                    Gender = createCaseDto.Gender,
                    AthleticActivity = createCaseDto.AthleticActivity,
                    Symptoms = createCaseDto.Symptoms,
                    InjuryLocation = createCaseDto.InjuryLocation,
                    PainSeverity = createCaseDto.PainSeverity,
                    MedicalHistory = createCaseDto.MedicalHistory ?? "",
                };

                _context.PatientInfos.Add(patientInfo);
                await _context.SaveChangesAsync();
                caseEntity.PatientInfoId = patientInfo.Id;
            }

            _context.Cases.Add(caseEntity);
            await _context.SaveChangesAsync();

            return MapToCaseDto(caseEntity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating case for user {UserId}", userId);
            throw;
        }
    }

    public async Task<CaseDto?> GetCaseByIdAsync(Guid caseId, Guid userId)
    {
        var caseEntity = await _context.Cases
            .Include(c => c.PatientInfo)
            .Include(c => c.AnalysisResults)
            .FirstOrDefaultAsync(c => c.Id == caseId && c.UserId == userId);

        return caseEntity != null ? MapToCaseDto(caseEntity) : null;
    }

    public async Task<List<CaseDto>> GetUserCasesAsync(Guid userId, int page = 1, int pageSize = 10)
    {
        var cases = await _context.Cases
            .Include(c => c.PatientInfo)
            .Include(c => c.AnalysisResults)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return cases.Select(MapToCaseDto).ToList();
    }

    public async Task<List<CaseDto>> GetAllCasesAsync(int page = 1, int pageSize = 10)
    {
        var cases = await _context.Cases
            .Include(c => c.PatientInfo)
            .Include(c => c.AnalysisResults)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return cases.Select(MapToCaseDto).ToList();
    }

    public async Task<bool> UpdateCaseStatusAsync(Guid caseId, string status)
    {
        var caseEntity = await _context.Cases.FindAsync(caseId);
        if (caseEntity == null) return false;

        caseEntity.Status = status;
        if (status == "Completed")
        {
            caseEntity.CompletedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteCaseAsync(Guid caseId, Guid userId)
    {
        var caseEntity = await _context.Cases
            .FirstOrDefaultAsync(c => c.Id == caseId && c.UserId == userId);

        if (caseEntity == null) return false;

        // Delete associated file
        await _fileStorage.DeleteFileAsync(caseEntity.ImagePath);

        _context.Cases.Remove(caseEntity);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<AnalysisResultDto> ProcessXRayAnalysisAsync(Guid caseId)
    {
        var caseEntity = await _context.Cases.FindAsync(caseId);
        if (caseEntity == null)
        {
            throw new ArgumentException("Case not found");
        }

        // Update case status to processing
        caseEntity.Status = "Processing";
        await _context.SaveChangesAsync();

        try
        {
            // Get AI analysis
            var aiResult = await _aiAnalysis.AnalyzeXRayAsync(caseEntity.ImagePath);
            
            // Generate PDF report
            var reportUrl = await _pdfReport.GenerateReportAsync(caseEntity, aiResult);

            var analysisResult = new AnalysisResult
            {
                CaseId = caseId,
                Diagnosis = aiResult.Diagnosis,
                ConfidenceScore = aiResult.ConfidenceScore,
                Recommendations = aiResult.Recommendations,
                UrgencyLevel = aiResult.UrgencyLevel,
                ReportUrl = reportUrl,
                AIModelVersion = aiResult.ModelVersion,
                ProcessingTime = aiResult.ProcessingTime
            };

            _context.AnalysisResults.Add(analysisResult);
            caseEntity.Status = "Completed";
            caseEntity.CompletedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();

            return MapToAnalysisResultDto(analysisResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing analysis for case {CaseId}", caseId);
            caseEntity.Status = "Failed";
            await _context.SaveChangesAsync();
            throw;
        }
    }

    public async Task<byte[]> GetReportAsync(string reportPath)
    {
        return await _pdfReport.GetReportAsync(reportPath);
    }

    private static string GenerateCaseNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);
        return $"CASE-{timestamp}-{random}";
    }

    private static CaseDto MapToCaseDto(Case caseEntity)
    {
        return new CaseDto
        {
            Id = caseEntity.Id,
            CaseNumber = caseEntity.CaseNumber,
            Title = caseEntity.Title,
            Description = caseEntity.Description,
            ImagePath = caseEntity.ImagePath,
            ImageFileName = caseEntity.ImageFileName,
            Status = caseEntity.Status,
            Priority = caseEntity.Priority,
            CreatedAt = caseEntity.CreatedAt,
            CompletedAt = caseEntity.CompletedAt,
            PatientInfo = caseEntity.PatientInfo != null ? MapToPatientInfoDto(caseEntity.PatientInfo) : null,
            AnalysisResults = caseEntity.AnalysisResults?.Select(MapToAnalysisResultDto).ToList() ?? new List<AnalysisResultDto>()
        };
    }

    private static PatientInfoDto MapToPatientInfoDto(PatientInfo patientInfo)
    {
        return new PatientInfoDto
        {
            Id = patientInfo.Id,
            PatientId = patientInfo.PatientId,
            AgeGroup = patientInfo.AgeGroup,
            Gender = patientInfo.Gender,
            AthleticActivity = patientInfo.AthleticActivity,
            Symptoms = patientInfo.Symptoms,
            InjuryLocation = patientInfo.InjuryLocation,
            PainSeverity = patientInfo.PainSeverity,
            MedicalHistory = patientInfo.MedicalHistory,
        };
    }

    private static AnalysisResultDto MapToAnalysisResultDto(AnalysisResult result)
    {
        return new AnalysisResultDto
        {
            Id = result.Id,
            Diagnosis = result.Diagnosis,
            ConfidenceScore = result.ConfidenceScore,
            Recommendations = result.Recommendations,
            UrgencyLevel = result.UrgencyLevel,
            ReportUrl = result.ReportUrl,
            AIModelVersion = result.AIModelVersion,
            ProcessingTime = result.ProcessingTime,
            CreatedAt = result.CreatedAt,
            IsReviewed = result.IsReviewed,
            DoctorNotes = result.DoctorNotes,
            ReviewedAt = result.ReviewedAt,
            CaseId = result.CaseId
        };
    }

}