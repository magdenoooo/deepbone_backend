using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Application.DTOs;

public class CreateSupportTicketDto
{
    [Required]
    public string Subject { get; set; } = string.Empty;
    
    [Required]
    public string Description { get; set; } = string.Empty;
    
    public string Category { get; set; } = "General";
    public string Priority { get; set; } = "Normal";
}

public class SupportTicketDto
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Resolution { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public UserDto User { get; set; } = null!;
}

public class DashboardSummaryDto
{
    public int TotalCases { get; set; }
    public int PendingCases { get; set; }
    public int CompletedCases { get; set; }
    public int UnreadNotifications { get; set; }
    public int OpenSupportTickets { get; set; }
    public List<CaseDto> RecentCases { get; set; } = new List<CaseDto>();
    public List<NotificationDto> RecentNotifications { get; set; } = new List<NotificationDto>();
}