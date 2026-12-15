namespace HelpDeskApi.Models
{
    public enum TicketCategory { Technical, Billing, Documentation, General }
    public enum TicketPriority { Low, Medium, High }
    public enum TicketStatus { Open, InProgress, Resolved, Closed }

    public class Ticket
    {
        public int Id { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }

        public TicketCategory Category { get; set; }   // AI set karegi
        public TicketPriority Priority { get; set; }    // AI set karegi
        public TicketStatus Status { get; set; } = TicketStatus.Open;

        public int CreatedById { get; set; }
        public User CreatedBy { get; set; }

        public int? AssignedToId { get; set; }
        public User AssignedTo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }

        public ICollection<TicketComment> Comments { get; set; }
    }
}
