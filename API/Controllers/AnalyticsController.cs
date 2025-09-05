using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Application.Services;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger)
    {
        _analyticsService = analyticsService;
        _logger = logger;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardSummaryDto>> GetDashboardSummary()
    {
        try
        {
            var userId = GetCurrentUserId();
            var summary = await _analyticsService.GetDashboardSummaryAsync(userId);
            
            return Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting dashboard summary for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving dashboard data" });
        }
    }

    [HttpGet("cases")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult> GetCaseAnalytics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var analytics = await _analyticsService.GetCaseAnalyticsAsync(startDate, endDate);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting case analytics");
            return BadRequest(new { message = "An error occurred while retrieving case analytics" });
        }
    }

    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> GetUserAnalytics()
    {
        try
        {
            var analytics = await _analyticsService.GetUserAnalyticsAsync();
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user analytics");
            return BadRequest(new { message = "An error occurred while retrieving user analytics" });
        }
    }

    [HttpGet("performance")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult> GetPerformanceAnalytics()
    {
        try
        {
            var analytics = await _analyticsService.GetPerformanceAnalyticsAsync();
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting performance analytics");
            return BadRequest(new { message = "An error occurred while retrieving performance analytics" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}