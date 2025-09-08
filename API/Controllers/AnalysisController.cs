using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Application.Services;
using deepbone_backend.Infrastructure.AI;
using deepbone_backend.Infrastructure.BackgroundServices;
using deepbone_backend.Infrastructure.Hubs;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnalysisController : ControllerBase
{
    private readonly ICaseService _caseService;
    private readonly IExternalAIAnalysisService _aiService;
    private readonly AnalysisProcessingService _processingService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<AnalysisController> _logger;

    public AnalysisController(
        ICaseService caseService,
        IExternalAIAnalysisService aiService,
        AnalysisProcessingService processingService,
        IHubContext<NotificationHub> hubContext,
        ILogger<AnalysisController> logger)
    {
        _caseService = caseService;
        _aiService = aiService;
        _processingService = processingService;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Upload and analyze X-Ray image synchronously
    /// </summary>
    /// <param name="request">Analysis request containing the image file</param>
    /// <returns>Analysis results</returns>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(AnalysisUploadResponseDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AnalysisUploadResponseDto>> UploadAndAnalyze([FromForm] AIAnalysisRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Starting analysis upload for user: {UserId}, File: {FileName}", 
                userId, request.Image.FileName);

            // Validate file
            if (request.Image == null || request.Image.Length == 0)
            {
                return BadRequest(new { message = "No image file provided" });
            }

            // Create case first
            var createCaseDto = new CreateCaseDto
            {
                Title = $"X-Ray Analysis - {request.Image.FileName}",
                Description = "Automated X-Ray analysis",
                ImageFile = request.Image,
                Priority = "Normal",
                AgeGroup = "Adult", // Default values
                Gender = "Unknown",
                AthleticActivity = "Unknown",
                Symptoms = "To be analyzed",
                InjuryLocation = "Unknown"
            };

            var caseDto = await _caseService.CreateCaseAsync(createCaseDto, userId);
            _logger.LogInformation("Case created: {CaseId}", caseDto.Id);

            try
            {
                // Update case status to processing
                await _caseService.UpdateCaseStatusAsync(caseDto.Id, "Processing");

                // Call AI service for analysis
                var aiResult = await _aiService.AnalyzeImageAsync(request.Image);

                // Process and save the analysis result
                var analysisResult = await _caseService.ProcessXRayAnalysisAsync(caseDto.Id);

                // Send SignalR notification
                await _hubContext.Clients.Group($"User_{userId}")
                    .SendAsync("ReceiveNotification", new
                    {
                        Type = "AnalysisCompleted",
                        CaseId = caseDto.Id,
                        Status = "Completed",
                        Diagnosis = aiResult.Diagnosis,
                        Confidence = aiResult.Confidence,
                        Urgency = aiResult.Urgency,
                        ProcessedAt = DateTime.UtcNow
                    });

                var response = new AnalysisUploadResponseDto
                {
                    CaseId = caseDto.Id,
                    Status = "Completed",
                    Diagnosis = aiResult.Diagnosis,
                    Confidence = aiResult.Confidence,
                    Recommendations = aiResult.Recommendations,
                    Urgency = aiResult.Urgency,
                    ProcessedAt = DateTime.UtcNow
                };

                _logger.LogInformation("Analysis completed successfully for Case: {CaseId}", caseDto.Id);
                return Ok(response);
            }
            catch (TimeoutException ex)
            {
                _logger.LogError(ex, "AI analysis timed out for Case: {CaseId}", caseDto.Id);
                await _caseService.UpdateCaseStatusAsync(caseDto.Id, "Failed");
                
                return StatusCode(408, new { 
                    message = "Analysis request timed out. Please try again later.",
                    caseId = caseDto.Id,
                    status = "Failed"
                });
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("circuit breaker"))
            {
                _logger.LogError(ex, "AI service unavailable for Case: {CaseId}", caseDto.Id);
                await _caseService.UpdateCaseStatusAsync(caseDto.Id, "Failed");
                
                return StatusCode(503, new { 
                    message = "AI analysis service is temporarily unavailable. Please try again later.",
                    caseId = caseDto.Id,
                    status = "Failed"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI analysis failed for Case: {CaseId}", caseDto.Id);
                await _caseService.UpdateCaseStatusAsync(caseDto.Id, "Failed");

                // Send failure notification
                await _hubContext.Clients.Group($"User_{userId}")
                    .SendAsync("ReceiveNotification", new
                    {
                        Type = "AnalysisFailed",
                        CaseId = caseDto.Id,
                        Status = "Failed",
                        Error = ex.Message,
                        ProcessedAt = DateTime.UtcNow
                    });

                return StatusCode(500, new { 
                    message = "Analysis failed. Please try again later.",
                    caseId = caseDto.Id,
                    status = "Failed",
                    error = ex.Message
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during analysis upload for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred during upload and analysis" });
        }
    }

    /// <summary>
    /// Upload image for asynchronous analysis (background processing)
    /// </summary>
    /// <param name="request">Analysis request containing the image file</param>
    /// <returns>Case information with processing status</returns>
    [HttpPost("upload-async")]
    [ProducesResponseType(typeof(object), 202)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult> UploadForAsyncAnalysis([FromForm] AIAnalysisRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Starting async analysis upload for user: {UserId}, File: {FileName}", 
                userId, request.Image.FileName);

            // Validate file
            if (request.Image == null || request.Image.Length == 0)
            {
                return BadRequest(new { message = "No image file provided" });
            }

            // Create case
            var createCaseDto = new CreateCaseDto
            {
                Title = $"X-Ray Analysis - {request.Image.FileName}",
                Description = "Automated X-Ray analysis (async)",
                ImageFile = request.Image,
                Priority = "Normal",
                AgeGroup = "Adult",
                Gender = "Unknown",
                AthleticActivity = "Unknown",
                Symptoms = "To be analyzed",
                InjuryLocation = "Unknown"
            };

            var caseDto = await _caseService.CreateCaseAsync(createCaseDto, userId);
            
            // Update status to processing
            await _caseService.UpdateCaseStatusAsync(caseDto.Id, "Processing");

            // Enqueue for background processing
            var job = new AnalysisJobDto
            {
                CaseId = caseDto.Id,
                ImagePath = caseDto.ImagePath,
                UserId = userId
            };

            await _processingService.EnqueueJobAsync(job);

            _logger.LogInformation("Case queued for async processing: {CaseId}", caseDto.Id);

            return Accepted(new
            {
                message = "Image uploaded successfully. Analysis is being processed.",
                caseId = caseDto.Id,
                status = "Processing",
                estimatedTime = "2-5 minutes"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during async analysis upload for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred during upload" });
        }
    }

    /// <summary>
    /// Get analysis status for a specific case
    /// </summary>
    /// <param name="caseId">Case ID</param>
    /// <returns>Analysis status and results if completed</returns>
    [HttpGet("status/{caseId}")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult> GetAnalysisStatus(Guid caseId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var caseDto = await _caseService.GetCaseByIdAsync(caseId, userId);

            if (caseDto == null)
            {
                return NotFound(new { message = "Case not found" });
            }

            var response = new
            {
                caseId = caseDto.Id,
                status = caseDto.Status,
                createdAt = caseDto.CreatedAt,
                completedAt = caseDto.CompletedAt,
                analysisResults = caseDto.AnalysisResults.Select(ar => new
                {
                    diagnosis = ar.Diagnosis,
                    confidence = ar.ConfidenceScore,
                    recommendations = ar.Recommendations,
                    urgency = ar.UrgencyLevel,
                    processedAt = ar.CreatedAt
                }).FirstOrDefault()
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting analysis status for case: {CaseId}", caseId);
            return StatusCode(500, new { message = "An error occurred while retrieving status" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}