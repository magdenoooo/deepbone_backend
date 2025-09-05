namespace deepbone_backend.Infrastructure.External;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendNotificationEmailAsync(string to, string notificationType, object data);
    Task SendSupportTicketEmailAsync(string to, string ticketNumber, string subject);
}