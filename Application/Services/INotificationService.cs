using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.Application.Services;

public interface INotificationService
{
    Task<List<NotificationDto>> GetUserNotificationsAsync(Guid userId, bool unreadOnly = false);
    Task<NotificationDto> CreateNotificationAsync(Guid userId, CreateNotificationDto createNotificationDto);
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId);
    Task<bool> MarkAllAsReadAsync(Guid userId);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<bool> DeleteNotificationAsync(Guid notificationId, Guid userId);
}