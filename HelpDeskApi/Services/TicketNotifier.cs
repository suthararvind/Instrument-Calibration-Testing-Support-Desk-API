using HelpDeskApi.Models;
using Microsoft.AspNetCore.SignalR;
using static HelpDeskApi.Dtos.TicketDtos;

public interface ITicketNotifier
{
    Task NotifyCommentAddedAsync(int ticketId, CommentResponseDto comment);
    Task NotifyStatusChangedAsync(int ticketId, string status, int createdById, int? assignedToId);
    Task NotifyTicketAssignedAsync(int ticketId, string subject, int agentId);
}

public class TicketNotifier : ITicketNotifier
{
    private readonly IHubContext<TicketHub> _hub; // allows you send the noti. from outside of this class also 

    public TicketNotifier(IHubContext<TicketHub> hub)
    {
        _hub = hub;
    }

    public Task NotifyCommentAddedAsync(int ticketId, CommentResponseDto comment)
    {
        return _hub.Clients.Group($"ticket-{ticketId}")
            .SendAsync("ReceiveComment", ticketId, comment);
    }

    public async Task NotifyStatusChangedAsync(int ticketId, string status, int createdById, int? assignedToId)
    {
        await _hub.Clients.User(createdById.ToString()) //jis user ne ticket create kiya hai usko ye notification bhejega
            .SendAsync("TicketStatusChanged", ticketId, status);

        if (assignedToId.HasValue)
        {
            await _hub.Clients.User(assignedToId.Value.ToString()) //Assigned Agent ko bhi notification milegi.
                .SendAsync("TicketStatusChanged", ticketId, status);
        }
    }

    //Admin ko notification nahi bhej raha, jab tak Admin creator ya assigned user na ho.
    public Task NotifyTicketAssignedAsync(int ticketId, string subject, int agentId)
    {
        return _hub.Clients.User(agentId.ToString())
            .SendAsync("TicketAssigned", ticketId, subject);
    }
}