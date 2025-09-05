using deepbone_backend.Application.DTOs;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.Application.Services;

public interface ISupportService
{
    Task<SupportTicketDto> CreateTicketAsync(Guid userId, CreateSupportTicketDto createTicketDto);
    Task<List<SupportTicketDto>> GetUserTicketsAsync(Guid userId);
    Task<SupportTicketDto?> GetTicketByIdAsync(Guid ticketId, Guid userId);
    Task<List<SupportTicketDto>> GetAllTicketsAsync(int page = 1, int pageSize = 10);
    Task<bool> UpdateTicketStatusAsync(Guid ticketId, string status, string? resolution = null);
    Task<bool> AssignTicketAsync(Guid ticketId, Guid assignedToId);
}