namespace HelpDeskApi.Models
{
    public class TicketComment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket Ticket { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public string Message { get; set; }
        public bool WasAiSuggested { get; set; } = false;  // AI draft tha ya agent ne khud likha

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
