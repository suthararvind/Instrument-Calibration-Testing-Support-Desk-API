using HelpDeskApi.Models;
using HelpDeskApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

//TicketHub connection aur group manage kar raha hai.

[Authorize]
public class TicketHub : Hub
{
    private readonly ITicketService _ticketService;

    public TicketHub(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    private int UserId => int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private UserRole Role => Enum.Parse<UserRole>(Context.User!.FindFirstValue(ClaimTypes.Role)!);

    // React ticket detail page khulte hi ye call karega
    public async Task JoinTicket(int ticketId)  //let cust opens the ticket detail page,then he will join the groupof that ticket
    {
        var ticket = await _ticketService.GetByIdAsync(ticketId, UserId, Role);
        if (ticket == null)
            throw new HubException("Is ticket ka access nahi hai.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }

    // ticket detail page band hone par //when i navigate to another page, then leave the group of that ticket
    public Task LeaveTicket(int ticketId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }
}