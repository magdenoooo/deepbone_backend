using System.Text.Json;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Extensions.Http;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Infrastructure.Configuration;

namespace deepbone_backend.Infrastructure.AI;

public class ExternalAIAnalysisService : IExternalAIAnalysisService
{
    private readonly HttpClient _httpClient;
    private readonly AIConfiguration _aiConfig;
    private readonly ILogger<ExternalAIAnalysisService> _logger;
    private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

    public ExternalAIAnalysisService(
        HttpClient httpClient,
        IOptions<AIConfiguration> aiConfig,
        ILogger<ExternalAIAnalysisService> logger)
    {
        _httpClient = httpClient;
        _aiConfig = aiConfig.Value;
        _logger = logger;

        // Configure Polly policies
        _retryPolicy = Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning("AI API retry attempt {RetryCount} after {Delay}ms. Reason: {Reason}",
                        retryCount, timespan.TotalMilliseconds, outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                })
            .WrapAsync(Policy
                .Handle<HttpRequestException>()
                .Or<TaskCanceledException>()
                .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 5,
                    durationOfBreak: TimeSpan.FromMinutes(1),
                    onBreak: (exception, duration) =>
                    {
                        _logger.LogError("AI API circuit breaker opened for {Duration}ms. Reason: {Reason}",
                            duration.TotalMilliseconds, exception.Exception?.Message ?? exception.Result?.StatusCode.ToString());
                    },
                    onReset: () =>
                    {
                        _logger.LogInformation("AI API circuit breaker reset");
                    }));
    }

    public async Task<AIAnalysisResponseDto> AnalyzeImageAsync(IFormFile file)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Starting AI analysis for image: {FileName}, Size: {Size} bytes", 
                file.FileName, file.Length);

            // Validate file
            if (file.Length == 0)
                throw new ArgumentException("File is empty");

            if (file.Length > _aiConfig.MaxFileSizeBytes)
                throw new ArgumentException($"File size exceeds maximum allowed size of {_aiConfig.MaxFileSizeBytes} bytes");

            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/dicom" };
            if (!allowedTypes.Contains(file.ContentType.ToLowerInvariant()))
                throw new ArgumentException($"File type {file.ContentType} is not supported");

            // Prepare multipart form data
            using var content = new MultipartFormDataContent();
            using var fileStream = file.OpenReadStream();
            using var streamContent = new StreamContent(fileStream);
            
            streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
            content.Add(streamContent, "file", file.FileName);

            // Add authentication header
            if (!string.IsNullOrEmpty(_aiConfig.ApiKey))
            {
                if (_aiConfig.AuthType.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
                {
                    _httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _aiConfig.ApiKey);
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Add("x-api-key", _aiConfig.ApiKey);
                }
            }

            // Set timeout
            using var cts = new CancellationTokenSource(_aiConfig.TimeoutSeconds * 1000);

            _logger.LogInformation("Sending request to AI API: {Url}", _aiConfig.Url);

            // Make the API call with retry and circuit breaker
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                return await _httpClient.PostAsync(_aiConfig.Url, content, cts.Token);
            });

            stopwatch.Stop();

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("AI API response received successfully in {ElapsedMs}ms. Response length: {Length}",
                    stopwatch.ElapsedMilliseconds, responseContent.Length);

                var result = JsonSerializer.Deserialize<AIAnalysisResponseDto>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (result == null)
                    throw new InvalidOperationException("Failed to deserialize AI API response");

                _logger.LogInformation("AI Analysis completed - Diagnosis: {Diagnosis}, Confidence: {Confidence}, Urgency: {Urgency}",
                    result.Diagnosis, result.Confidence, result.Urgency);

                return result;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("AI API returned error status {StatusCode}: {Error}. Elapsed: {ElapsedMs}ms",
                    response.StatusCode, errorContent, stopwatch.ElapsedMilliseconds);
                
                throw new HttpRequestException($"AI API returned {response.StatusCode}: {errorContent}");
            }
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            stopwatch.Stop();
            _logger.LogError("AI API request timed out after {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
            throw new TimeoutException($"AI API request timed out after {_aiConfig.TimeoutSeconds} seconds");
        }
        catch (CircuitBreakerOpenException ex)
        {
            stopwatch.Stop();
            _logger.LogError("AI API circuit breaker is open: {Message}", ex.Message);
            throw new InvalidOperationException("AI service is temporarily unavailable due to repeated failures");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error during AI analysis. Elapsed: {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(5000); // 5 second timeout for health check
            var response = await _httpClient.GetAsync($"{_aiConfig.Url}/health", cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}