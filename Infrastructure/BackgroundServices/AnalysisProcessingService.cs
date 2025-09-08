using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.AI;
using deepbone_backend.Infrastructure.Hubs;

namespace deepbone_backend.Infrastructure.BackgroundServices;

public class AnalysisProcessingService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AnalysisProcessingService> _logger;
    private readonly Channel<AnalysisJobDto> _queue;

    public AnalysisProcessingService(
        IServiceProvider serviceProvider,
        ILogger<AnalysisProcessingService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        
        // Create unbounded channel for job queue
        var options = new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        };
        _queue = Channel.CreateUnbounded<AnalysisJobDto>(options);
    }

    public async Task EnqueueJobAsync(AnalysisJobDto job)
    {
        await _queue.Writer.WriteAsync(job);
        _logger.LogInformation("Analysis job enqueued for Case: {CaseId}", job.CaseId);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Analysis Processing Service started");

        await foreach (var job in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAnalysisJobAsync(job);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing analysis job for Case: {CaseId}", job.CaseId);
                await HandleJobFailureAsync(job.CaseId, ex.Message);
            }
        }
    }

    private async Task ProcessAnalysisJobAsync(AnalysisJobDto job)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var aiService = scope.ServiceProvider.GetRequiredService<IExternalAIAnalysisService>();
        var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

        _logger.LogInformation("Processing analysis job for Case: {CaseId}", job.CaseId);

        // Get the case
        var caseEntity = await context.Cases.FindAsync(job.CaseId);
        if (caseEntity == null)
        {
            _logger.LogError("Case not found: {CaseId}", job.CaseId);
            return;
        }

        try
        {
            // Read the image file
            var imagePath = Path.Combine("uploads", job.ImagePath);
            if (!File.Exists(imagePath))
            {
                throw new FileNotFoundException($"Image file not found: {imagePath}");
            }

            // Create IFormFile from the saved image
            using var fileStream = new FileStream(imagePath, FileMode.Open, FileAccess.Read);
            var formFile = new FormFile(fileStream, 0, fileStream.Length, "file", Path.GetFileName(imagePath))
            {
                Headers = new HeaderDictionary(),
                ContentType = GetContentType(imagePath)
            };

            // Call AI service
            var aiResult = await aiService.AnalyzeImageAsync(formFile);

            // Save analysis result
            var analysisResult = new AnalysisResult
            {
                CaseId = job.CaseId,
                Diagnosis = aiResult.Diagnosis,
                ConfidenceScore = (decimal)aiResult.Confidence,
                Recommendations = aiResult.Recommendations,
                UrgencyLevel = aiResult.Urgency,
                AIModelVersion = "External-API-v1.0",
                ProcessingTime = $"{DateTime.UtcNow.Subtract(job.CreatedAt).TotalSeconds:F1} seconds"
            };

            context.AnalysisResults.Add(analysisResult);

            // Update case status
            caseEntity.Status = "Completed";
            caseEntity.CompletedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();

            _logger.LogInformation("Analysis completed for Case: {CaseId}, Diagnosis: {Diagnosis}, Confidence: {Confidence}",
                job.CaseId, aiResult.Diagnosis, aiResult.Confidence);

            // Send SignalR notification
            await hubContext.Clients.Group($"User_{job.UserId}")
                .SendAsync("ReceiveNotification", new
                {
                    Type = "AnalysisCompleted",
                    CaseId = job.CaseId,
                    Status = "Completed",
                    Diagnosis = aiResult.Diagnosis,
                    Confidence = aiResult.Confidence,
                    Urgency = aiResult.Urgency,
                    ProcessedAt = DateTime.UtcNow
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI analysis failed for Case: {CaseId}", job.CaseId);
            await HandleJobFailureAsync(job.CaseId, ex.Message);
        }
    }

    private async Task HandleJobFailureAsync(Guid caseId, string errorMessage)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

        var caseEntity = await context.Cases.FindAsync(caseId);
        if (caseEntity != null)
        {
            caseEntity.Status = "Failed";
            await context.SaveChangesAsync();

            // Send failure notification
            await hubContext.Clients.Group($"User_{caseEntity.UserId}")
                .SendAsync("ReceiveNotification", new
                {
                    Type = "AnalysisFailed",
                    CaseId = caseId,
                    Status = "Failed",
                    Error = errorMessage,
                    ProcessedAt = DateTime.UtcNow
                });
        }
    }

    private static string GetContentType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".dcm" => "application/dicom",
            _ => "application/octet-stream"
        };
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Analysis Processing Service stopping");
        _queue.Writer.Complete();
        await base.StopAsync(cancellationToken);
    }
}