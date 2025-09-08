using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Application.Services;
using deepbone_backend.Infrastructure.Storage;
using deepbone_backend.Infrastructure.External;
using deepbone_backend.Infrastructure.Hubs;
using deepbone_backend.Infrastructure.AI;
using deepbone_backend.Infrastructure.Configuration;
using deepbone_backend.Infrastructure.BackgroundServices;
using deepbone_backend.Infrastructure.HealthChecks;
using Polly;
using Polly.Extensions.Http;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        builder.Host.UseSerilog();

        // Add services to the container
        builder.Services.AddControllers();

        // Configure Entity Framework with SQL Server
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        // Configure AI settings
        builder.Services.Configure<AIConfiguration>(
            builder.Configuration.GetSection(AIConfiguration.SectionName));

        // Configure JWT Authentication
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
                };
            });

        // Configure CORS
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        // Register application services
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<ICaseService, CaseService>();
        builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<ISupportService, SupportService>();
        builder.Services.AddScoped<IFileStorageService, FileStorageService>();
        builder.Services.AddScoped<IEmailService, EmailService>();
        builder.Services.AddScoped<IAIAnalysisService, AIAnalysisService>();
        builder.Services.AddScoped<IPdfReportService, PdfReportService>();
        builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
        builder.Services.AddScoped<IExternalAIAnalysisService, ExternalAIAnalysisService>();

        // Configure HttpClient for AI service
        builder.Services.AddHttpClient<IExternalAIAnalysisService, ExternalAIAnalysisService>(client =>
        {
            var aiConfig = builder.Configuration.GetSection("AI").Get<AIConfiguration>();
            client.Timeout = TimeSpan.FromSeconds(aiConfig?.TimeoutSeconds ?? 30);
            client.DefaultRequestHeaders.Add("User-Agent", "DeepBone-API/1.0");
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        // Add background services
        builder.Services.AddSingleton<AnalysisProcessingService>();
        builder.Services.AddHostedService<AnalysisProcessingService>(provider => 
            provider.GetRequiredService<AnalysisProcessingService>());

        // Add SignalR
        builder.Services.AddSignalR();

        // Configure Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "DeepBone Analysis API",
                Version = "v1",
                Description = "Backend API for AI-powered bone analysis system"
            });
            
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });
            
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new string[] { }
                }
            });
            
            // Add examples for Analysis endpoints
            c.SchemaFilter<AnalysisSchemaFilter>();
        });

        // Add Health Checks
        builder.Services.AddHealthChecks()
            .AddCheck<AIServiceHealthCheck>("ai_service")
            .AddDbContextCheck<ApplicationDbContext>("database");

        var app = builder.Build();

        // Configure the HTTP request pipeline
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "DeepBone Analysis API v1");
            c.RoutePrefix = "swagger"; // Swagger UI at /swagger
        });

        app.UseCors("AllowAll");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHub<NotificationHub>("/notificationHub");
        app.MapHealthChecks("/health");

        // Initialize database
        using (var scope = app.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await DbInitializer.InitializeAsync(context);
        }

        app.Run();
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromMinutes(1));
    }
}
