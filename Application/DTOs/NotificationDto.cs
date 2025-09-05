using System.ComponentModel.DataAnnotations;

namespace deepbone_backend.Application.DTOs;

public class CreateNotificationDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    public string Message { get; set; } = string.Empty;
    
    public string Type { get; set; } = "Info";
    public string Category { get; set; } = "General";
    public string? ActionUrl { get; set; }
    public string? RelatedEntityId { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? ActionUrl { get; set; }
    public string? RelatedEntityId { get; set; }
}

public class MarkNotificationReadDto
{
    public Guid NotificationId { get; set; }
}