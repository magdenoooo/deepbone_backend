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
public class CasesController : ControllerBase
{
    private readonly ICaseService _caseService;
    private readonly ILogger<CasesController> _logger;

    public CasesController(ICaseService caseService, ILogger<CasesController> logger)
    {
        _caseService = caseService;
        _logger = logger;
    }

    [HttpPost("upload")]
    public async Task<ActionResult<CaseDto>> UploadCase([FromForm] CreateCaseDto createCaseDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var caseDto = await _caseService.CreateCaseAsync(createCaseDto, userId);
            
            _logger.LogInformation("Case created successfully: {CaseId} for user: {UserId}", caseDto.Id, userId);
            return CreatedAtAction(nameof(GetCase), new { id = caseDto.Id }, caseDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating case for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CaseDto>> GetCase(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var caseDto = await _caseService.GetCaseByIdAsync(id, userId);
            
            if (caseDto == null)
            {
                return NotFound();
            }

            return Ok(caseDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting case: {CaseId} for user: {UserId}", id, GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving the case" });
        }
    }

    [HttpGet("my-cases")]
    public async Task<ActionResult<List<CaseDto>>> GetMyCases([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var userId = GetCurrentUserId();
            var cases = await _caseService.GetUserCasesAsync(userId, page, pageSize);
            
            return Ok(cases);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cases for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving cases" });
        }
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<List<CaseDto>>> GetAllCases([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var cases = await _caseService.GetAllCasesAsync(page, pageSize);
            return Ok(cases);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all cases");
            return BadRequest(new { message = "An error occurred while retrieving cases" });
        }
    }

    [HttpPost("{id}/analyze")]
    public async Task<ActionResult<AnalysisResultDto>> AnalyzeCase(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var caseDto = await _caseService.GetCaseByIdAsync(id, userId);
            
            if (caseDto == null)
            {
                return NotFound();
            }

            var analysisResult = await _caseService.ProcessXRayAnalysisAsync(id);
            
            _logger.LogInformation("Analysis completed for case: {CaseId}", id);
            return Ok(analysisResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing case: {CaseId}", id);
            return BadRequest(new { message = "An error occurred during analysis" });
        }
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult> UpdateCaseStatus(Guid id, [FromBody] UpdateCaseStatusDto updateStatusDto)
    {
        try
        {
            var success = await _caseService.UpdateCaseStatusAsync(id, updateStatusDto.Status);
            
            if (!success)
            {
                return NotFound();
            }

            return Ok(new { message = "Case status updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating case status: {CaseId}", id);
            return BadRequest(new { message = "An error occurred while updating case status" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteCase(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _caseService.DeleteCaseAsync(id, userId);
            
            if (!success)
            {
                return NotFound();
            }

            return Ok(new { message = "Case deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting case: {CaseId} for user: {UserId}", id, GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while deleting the case" });
        }
    }

    [HttpGet("{id}/report")]
    public async Task<ActionResult> DownloadReport(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var caseDto = await _caseService.GetCaseByIdAsync(id, userId);
            
            if (caseDto == null)
            {
                return NotFound();
            }

            var analysisResult = caseDto.AnalysisResults.FirstOrDefault();
            if (analysisResult?.ReportUrl == null)
            {
                return NotFound(new { message = "Report not available" });
            }

            var reportBytes = await _caseService.GetReportAsync(analysisResult.ReportUrl);
            return File(reportBytes, "application/pdf", $"report_{caseDto.CaseNumber}.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading report for case: {CaseId}", id);
            return BadRequest(new { message = "An error occurred while downloading the report" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}

public class UpdateCaseStatusDto
{
    public string Status { get; set; } = string.Empty;
}