using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.Application.Services;

public interface IAnalyticsService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(Guid userId);
    Task<object> GetCaseAnalyticsAsync(DateTime? startDate = null, DateTime? endDate = null);
    Task<object> GetUserAnalyticsAsync();
    Task<object> GetPerformanceAnalyticsAsync();
}