using Microsoft.EntityFrameworkCore;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;
using deepbone_backend.Infrastructure.Db;
using deepbone_backend.Infrastructure.External;

namespace deepbone_backend.Application.Services;

public class SupportService : ISupportService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<SupportService> _logger;

    public SupportService(ApplicationDbContext context, IEmailService emailService, ILogger<SupportService> logger)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<SupportTicketDto> CreateTicketAsync(Guid userId, CreateSupportTicketDto createTicketDto)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }

        var ticketNumber = GenerateTicketNumber();

        var ticket = new SupportTicket
        {
            UserId = userId,
            TicketNumber = ticketNumber,
            Subject = createTicketDto.Subject,
            Description = createTicketDto.Description,
            Category = createTicketDto.Category,
            Priority = createTicketDto.Priority
        };

        _context.SupportTickets.Add(ticket);
        await _context.SaveChangesAsync();

        // Send email notification
        try
        {
            await _emailService.SendSupportTicketEmailAsync(user.Email, ticketNumber, createTicketDto.Subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send support ticket email for ticket {TicketNumber}", ticketNumber);
        }

        return MapToSupportTicketDto(ticket, user);
    }

    public async Task<List<SupportTicketDto>> GetUserTicketsAsync(Guid userId)
    {
        var tickets = await _context.SupportTickets
            .Include(t => t.User)
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return tickets.Select(t => MapToSupportTicketDto(t, t.User)).ToList();
    }

    public async Task<SupportTicketDto?> GetTicketByIdAsync(Guid ticketId, Guid userId)
    {
        var ticket = await _context.SupportTickets
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == ticketId && t.UserId == userId);

        return ticket != null ? MapToSupportTicketDto(ticket, ticket.User) : null;
    }

    public async Task<List<SupportTicketDto>> GetAllTicketsAsync(int page = 1, int pageSize = 10)
    {
        var tickets = await _context.SupportTickets
            .Include(t => t.User)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return tickets.Select(t => MapToSupportTicketDto(t, t.User)).ToList();
    }

    public async Task<bool> UpdateTicketStatusAsync(Guid ticketId, string status, string? resolution = null)
    {
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null) return false;

        ticket.Status = status;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(resolution))
        {
            ticket.Resolution = resolution;
        }

        if (status == "Resolved" || status == "Closed")
        {
            ticket.ResolvedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AssignTicketAsync(Guid ticketId, Guid assignedToId)
    {
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null) return false;

        ticket.AssignedToId = assignedToId;
        ticket.UpdatedAt = DateTime.UtcNow;
        ticket.Status = "InProgress";

        await _context.SaveChangesAsync();
        return true;
    }

    private static string GenerateTicketNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(100, 999);
        return $"TKT-{timestamp}-{random}";
    }

    private static SupportTicketDto MapToSupportTicketDto(SupportTicket ticket, User user)
    {
        return new SupportTicketDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Subject = ticket.Subject,
            Description = ticket.Description,
            Category = ticket.Category,
            Priority = ticket.Priority,
            Status = ticket.Status,
            Resolution = ticket.Resolution,
            CreatedAt = ticket.CreatedAt,
            ResolvedAt = ticket.ResolvedAt,
            UpdatedAt = ticket.UpdatedAt,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                IsActive = user.IsActive
            }
        };
    }
}