using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Application.DTOs;

public class CreateCaseDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    [Required]
    public IFormFile ImageFile { get; set; } = null!;
    
    public string Priority { get; set; } = "Normal";
    
    // Patient information
    public string? PatientId { get; set; }
    public string AgeGroup { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string AthleticActivity { get; set; } = string.Empty;
    public string Symptoms { get; set; } = string.Empty;
    public string InjuryLocation { get; set; } = string.Empty;
    public int PainSeverity { get; set; } = 0;
    public string? MedicalHistory { get; set; }
}

public class CaseDto
{
    public Guid Id { get; set; }
    public string CaseNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string ImageFileName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public PatientInfoDto? PatientInfo { get; set; }
    public List<AnalysisResultDto> AnalysisResults { get; set; } = new List<AnalysisResultDto>();
}

public class PatientInfoDto
{
    public Guid Id { get; set; }
    public string PatientId { get; set; } = string.Empty;
    public string AgeGroup { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string AthleticActivity { get; set; } = string.Empty;
    public string Symptoms { get; set; } = string.Empty;
    public string InjuryLocation { get; set; } = string.Empty;
    public int PainSeverity { get; set; }
    public string MedicalHistory { get; set; } = string.Empty;
}