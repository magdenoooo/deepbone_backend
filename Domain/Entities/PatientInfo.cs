using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Domain.Entities;

public class PatientInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public string PatientId { get; set; } = string.Empty;
    
    public string AgeGroup { get; set; } = string.Empty; // Child, Teen, Adult, Senior
    
    public string Gender { get; set; } = string.Empty; // Male, Female, Other
    
    public string AthleticActivity { get; set; } = string.Empty; // None, Recreational, Competitive, Professional
    
    public string Symptoms { get; set; } = string.Empty;
    
    public string InjuryLocation { get; set; } = string.Empty;
    
    public int PainSeverity { get; set; } = 0; // 0-10 scale
    
    public string MedicalHistory { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
    
    // Navigation properties
    public virtual ICollection<Case> Cases { get; set; } = new List<Case>();
}