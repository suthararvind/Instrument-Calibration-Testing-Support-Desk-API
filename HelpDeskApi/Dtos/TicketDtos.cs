using HelpDeskApi.Models;

namespace HelpDeskApi.Dtos
{
    public class TicketDtos
    {
        public class CreateTicketDto
        {
            public string Subject { get; set; }
            public string Description { get; set; }
        }

        public class AssignTicketDto
        {
            public int AgentId { get; set; }
        }

        public class UpdateStatusDto
        {
            public TicketStatus Status { get; set; }
        }

        public class AddCommentDto
        {
            public string? Message { get; set; }
            public bool WasAiSuggested { get; set; }
        }

        public class CommentResponseDto
        {
            public int Id { get; set; }
            public int UserId { get; set; }
            public string UserName { get; set; }
            public string UserRole { get; set; }
            public string Message { get; set; }
            public bool WasAiSuggested { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        public class TicketListItemDto
        {
            public int Id { get; set; }
            public string Subject { get; set; }
            public TicketCategory Category { get; set; }
            public TicketPriority Priority { get; set; }
            public TicketStatus Status { get; set; }
            public string CreatedByName { get; set; }
            public string? AssignedToName { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        public class TicketDetailDto : TicketListItemDto
        {
            public string Description { get; set; }
            public DateTime? ResolvedAt { get; set; }
            public List<CommentResponseDto> Comments { get; set; } = new();
        }
    }
}
