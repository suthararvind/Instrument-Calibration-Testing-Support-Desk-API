using HelpDeskApi.Models;
using HelpDeskApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static HelpDeskApi.Dtos.TicketDtos;

[ApiController]
[Route("/[controller]")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public TicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private UserRole Role => Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!);

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(CreateTicketDto dto)
    {
        var result = await _ticketService.CreateAsync(UserId, dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetList()
    {
        return Ok(await _ticketService.GetListAsync(UserId, Role));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _ticketService.GetByIdAsync(id, UserId, Role);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpPut("{id}/assign")]
    [Authorize(Roles = "Admin")] 
    public async Task<IActionResult> Assign(int id, AssignTicketDto dto)
    {
        var ok = await _ticketService.AssignAsync(id, dto.AgentId);
        if (!ok)
            return BadRequest("Ticket nahi mila ya AgentId valid Agent ka nahi hai.");

        return NoContent();
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateStatusDto dto)
    {
        var ok = await _ticketService.UpdateStatusAsync(id, UserId, Role, dto.Status);
        if (!ok)
            return NotFound();

        return NoContent();
    }

    [HttpPost("{id}/comments")]
    public async Task<IActionResult> AddComment(int id, AddCommentDto dto)
    {
        var result = await _ticketService.AddCommentAsync(id, UserId, Role, dto);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpPost("{id}/suggest-reply")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> SuggestReply(int id)
    {
        var reply = await _ticketService.SuggestReplyAsync(id, UserId, Role);
        if (reply == null)
            return NotFound("Ticket not found or AI reply not available.");

        return Ok(new { suggestedReply = reply });
    }
}