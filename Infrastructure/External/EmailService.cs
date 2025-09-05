namespace deepbone_backend.Infrastructure.External;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly IConfiguration _configuration;

    public EmailService(ILogger<EmailService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // Placeholder implementation - integrate with your email service provider
        _logger.LogInformation("Sending email to: {To}, Subject: {Subject}", to, subject);
        
        // TODO: Implement actual email sending logic using SendGrid, SMTP, or other email service
        await Task.Delay(100); // Simulate async operation
        
        _logger.LogInformation("Email sent successfully to: {To}", to);
    }

    public async Task SendNotificationEmailAsync(string to, string notificationType, object data)
    {
        var subject = $"AI X-Ray Analysis - {notificationType}";
        var body = $"You have a new notification: {notificationType}";
        
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendSupportTicketEmailAsync(string to, string ticketNumber, string subject)
    {
        var emailSubject = $"Support Ticket #{ticketNumber} Created";
        var body = $"Your support ticket has been created successfully. Ticket Number: {ticketNumber}, Subject: {subject}";
        
        await SendEmailAsync(to, emailSubject, body);
    }
}