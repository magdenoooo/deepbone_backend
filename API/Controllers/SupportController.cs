using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using deepbone_backend.Application.DTOs;
using deepbone_backend.Application.Services;
using deepbone_backend.Domain.Entities;

namespace deepbone_backend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SupportController : ControllerBase
{
    private readonly ISupportService _supportService;
    private readonly ILogger<SupportController> _logger;

    public SupportController(ISupportService supportService, ILogger<SupportController> logger)
    {
        _supportService = supportService;
        _logger = logger;
    }

    [HttpPost("tickets")]
    public async Task<ActionResult<SupportTicketDto>> CreateTicket(CreateSupportTicketDto createTicketDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var ticket = await _supportService.CreateTicketAsync(userId, createTicketDto);
            
            _logger.LogInformation("Support ticket created: {TicketNumber} for user: {UserId}", ticket.TicketNumber, userId);
            return CreatedAtAction(nameof(GetTicket), new { id = ticket.Id }, ticket);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating support ticket for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("tickets/{id}")]
    public async Task<ActionResult<SupportTicketDto>> GetTicket(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var ticket = await _supportService.GetTicketByIdAsync(id, userId);
            
            if (ticket == null)
            {
                return NotFound();
            }

            return Ok(ticket);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting support ticket: {TicketId} for user: {UserId}", id, GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving the ticket" });
        }
    }

    [HttpGet("tickets")]
    public async Task<ActionResult<List<SupportTicketDto>>> GetMyTickets()
    {
        try
        {
            var userId = GetCurrentUserId();
            var tickets = await _supportService.GetUserTicketsAsync(userId);
            
            return Ok(tickets);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting support tickets for user: {UserId}", GetCurrentUserId());
            return BadRequest(new { message = "An error occurred while retrieving tickets" });
        }
    }

    [HttpGet("tickets/all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<SupportTicketDto>>> GetAllTickets([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var tickets = await _supportService.GetAllTicketsAsync(page, pageSize);
            return Ok(tickets);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all support tickets");
            return BadRequest(new { message = "An error occurred while retrieving tickets" });
        }
    }

    [HttpPut("tickets/{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> UpdateTicketStatus(Guid id, [FromBody] UpdateTicketStatusDto updateStatusDto)
    {
        try
        {
            var success = await _supportService.UpdateTicketStatusAsync(id, updateStatusDto.Status, updateStatusDto.Resolution);
            
            if (!success)
            {
                return NotFound();
            }

            return Ok(new { message = "Ticket status updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating ticket status: {TicketId}", id);
            return BadRequest(new { message = "An error occurred while updating ticket status" });
        }
    }

    [HttpPut("tickets/{id}/assign")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> AssignTicket(Guid id, [FromBody] AssignTicketDto assignTicketDto)
    {
        try
        {
            var success = await _supportService.AssignTicketAsync(id, assignTicketDto.AssignedToId);
            
            if (!success)
            {
                return NotFound();
            }

            return Ok(new { message = "Ticket assigned successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning ticket: {TicketId}", id);
            return BadRequest(new { message = "An error occurred while assigning ticket" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}

public class UpdateTicketStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? Resolution { get; set; }
}

public class AssignTicketDto
{
    public Guid AssignedToId { get; set; }
}