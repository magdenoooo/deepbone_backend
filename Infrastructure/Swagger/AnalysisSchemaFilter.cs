using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using deepbone_backend.Application.DTOs;

namespace deepbone_backend.Infrastructure.Swagger;

public class AnalysisSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type == typeof(AIAnalysisRequestDto))
        {
            schema.Example = new Microsoft.OpenApi.Any.OpenApiObject
            {
                ["image"] = new Microsoft.OpenApi.Any.OpenApiString("(binary file)"),
                ["caseId"] = new Microsoft.OpenApi.Any.OpenApiString("optional-case-id-guid")
            };
        }
        else if (context.Type == typeof(AnalysisUploadResponseDto))
        {
            schema.Example = new Microsoft.OpenApi.Any.OpenApiObject
            {
                ["caseId"] = new Microsoft.OpenApi.Any.OpenApiString("123e4567-e89b-12d3-a456-426614174000"),
                ["status"] = new Microsoft.OpenApi.Any.OpenApiString("Completed"),
                ["diagnosis"] = new Microsoft.OpenApi.Any.OpenApiString("No significant abnormalities detected"),
                ["confidence"] = new Microsoft.OpenApi.Any.OpenApiDouble(0.92),
                ["recommendations"] = new Microsoft.OpenApi.Any.OpenApiString("Continue regular monitoring. No immediate action required."),
                ["urgency"] = new Microsoft.OpenApi.Any.OpenApiString("Low"),
                ["processedAt"] = new Microsoft.OpenApi.Any.OpenApiString("2025-01-07T10:30:00Z")
            };
        }
    }
}