using HelpDeskApi.Models;
using static HelpDeskApi.Dtos.TicketDtos;

namespace HelpDeskApi.Services
{
    public interface ITicketService
    {
        Task<TicketDetailDto> CreateAsync(int userId, CreateTicketDto dto);
        Task<List<TicketListItemDto>> GetListAsync(int userId, UserRole role);
        Task<TicketDetailDto?> GetByIdAsync(int ticketId, int userId, UserRole role);
        Task<bool> AssignAsync(int ticketId, int agentId);
        Task<bool> UpdateStatusAsync(int ticketId, int userId, UserRole role, TicketStatus status);
        Task<CommentResponseDto?> AddCommentAsync(int ticketId, int userId, UserRole role, AddCommentDto dto);
        Task<string?> SuggestReplyAsync(int ticketId, int userId, UserRole role);
    }
}
