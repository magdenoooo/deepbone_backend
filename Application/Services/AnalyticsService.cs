using Microsoft.EntityFrameworkCore;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.Db;

namespace deepbone_backend.Application.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(ApplicationDbContext context, ILogger<AnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(Guid userId)
    {
        var totalCases = await _context.Cases.CountAsync(c => c.UserId == userId);
        var pendingCases = await _context.Cases.CountAsync(c => c.UserId == userId && c.Status == "Pending");
        var completedCases = await _context.Cases.CountAsync(c => c.UserId == userId && c.Status == "Completed");
        var unreadNotifications = await _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        var openSupportTickets = await _context.SupportTickets.CountAsync(s => s.UserId == userId && s.Status == "Open");

        var recentCases = await _context.Cases
            .Include(c => c.PatientInfo)
            .Include(c => c.AnalysisResults)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .Select(c => MapToCaseDto(c))
            .ToListAsync();

        var recentNotifications = await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => MapToNotificationDto(n))
            .ToListAsync();

        return new DashboardSummaryDto
        {
            TotalCases = totalCases,
            PendingCases = pendingCases,
            CompletedCases = completedCases,
            UnreadNotifications = unreadNotifications,
            OpenSupportTickets = openSupportTickets,
            RecentCases = recentCases,
            RecentNotifications = recentNotifications
        };
    }

    public async Task<object> GetCaseAnalyticsAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        startDate ??= DateTime.UtcNow.AddDays(-30);
        endDate ??= DateTime.UtcNow;

        var casesQuery = _context.Cases.Where(c => c.CreatedAt >= startDate && c.CreatedAt <= endDate);

        var totalCases = await casesQuery.CountAsync();
        var completedCases = await casesQuery.CountAsync(c => c.Status == "Completed");
        var pendingCases = await casesQuery.CountAsync(c => c.Status == "Pending");
        var failedCases = await casesQuery.CountAsync(c => c.Status == "Failed");

        var casesByDay = await casesQuery
            .GroupBy(c => c.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync();

        return new
        {
            Summary = new
            {
                TotalCases = totalCases,
                CompletedCases = completedCases,
                PendingCases = pendingCases,
                FailedCases = failedCases,
                CompletionRate = totalCases > 0 ? (double)completedCases / totalCases * 100 : 0
            },
            CasesByDay = casesByDay,
            Period = new { StartDate = startDate, EndDate = endDate }
        };
    }

    public async Task<object> GetUserAnalyticsAsync()
    {
        var totalUsers = await _context.Users.CountAsync();
        var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
        var doctorUsers = await _context.Doctors.CountAsync();

        var usersByMonth = await _context.Users
            .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
            .Select(g => new { 
                Year = g.Key.Year, 
                Month = g.Key.Month, 
                Count = g.Count() 
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync();

        return new
        {
            Summary = new
            {
                TotalUsers = totalUsers,
                ActiveUsers = activeUsers,
                DoctorUsers = doctorUsers,
                RegularUsers = totalUsers - doctorUsers
            },
            UsersByMonth = usersByMonth
        };
    }

    public async Task<object> GetPerformanceAnalyticsAsync()
    {
        var averageProcessingTime = await _context.AnalysisResults
            .Where(ar => !string.IsNullOrEmpty(ar.ProcessingTime))
            .Select(ar => ar.ProcessingTime)
            .ToListAsync();

        var highConfidenceResults = await _context.AnalysisResults
            .CountAsync(ar => ar.ConfidenceScore >= 0.8m);

        var totalResults = await _context.AnalysisResults.CountAsync();

        var severityDistribution = await _context.AnalysisResults
            .GroupBy(ar => ar.UrgencyLevel)
            .Select(g => new { UrgencyLevel = g.Key, Count = g.Count() })
            .ToListAsync();

        return new
        {
            Summary = new
            {
                TotalAnalyses = totalResults,
                HighConfidenceResults = highConfidenceResults,
                AverageConfidence = totalResults > 0 ? await _context.AnalysisResults.AverageAsync(ar => ar.ConfidenceScore) : 0,
                HighConfidenceRate = totalResults > 0 ? (double)highConfidenceResults / totalResults * 100 : 0
            },
            UrgencyDistribution = severityDistribution,
            ProcessingTimes = averageProcessingTime.Take(100) // Sample of recent processing times
        };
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

    private static string GenerateCaseNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);
        return $"CASE-{timestamp}-{random}";
    }

    private static NotificationDto MapToNotificationDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            Category = notification.Category,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
            ActionUrl = notification.ActionUrl,
            RelatedEntityId = notification.RelatedEntityId
        };
    }
}