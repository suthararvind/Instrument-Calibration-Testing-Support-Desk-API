using HelpDeskApi.Data;
using HelpDeskApi.Models;
using HelpDeskApi.Services;
using Microsoft.EntityFrameworkCore;
using static HelpDeskApi.Dtos.TicketDtos;

public class TicketService : ITicketService
{
    private readonly AppDbContext _db;
    private readonly IGeminiService _gemini;
    private readonly ITicketNotifier _notifier; 

    public TicketService(AppDbContext db, IGeminiService gemini, ITicketNotifier notifier)
    {
        _db = db;
        _gemini = gemini;
        _notifier = notifier;
    }

    public async Task<TicketDetailDto> CreateAsync(int userId, CreateTicketDto dto)
    {
        var analysis = await _gemini.AnalyzeTicketAsync(dto.Subject, dto.Description);

        var ticket = new Ticket
        {
            Subject = dto.Subject,
            Description = dto.Description,
            Category = analysis?.Category ?? TicketCategory.General,   // AI fail hui toh default
            Priority = analysis?.Priority ?? TicketPriority.Medium,
            Status = TicketStatus.Open,
            CreatedById = userId
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(ticket.Id, userId, UserRole.Customer))!;
    }

    public async Task<List<TicketListItemDto>> GetListAsync(int userId, UserRole role)
    {
        var query = _db.Tickets.AsNoTracking().AsQueryable();

        if (role == UserRole.Customer)
            query = query.Where(t => t.CreatedById == userId);
        else if (role == UserRole.Agent)
            query = query.Where(t => t.AssignedToId == userId);
        // Admin ko saare tickets dikhenge

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketListItemDto
            {
                Id = t.Id,
                Subject = t.Subject,
                Category = t.Category,
                Priority = t.Priority,
                Status = t.Status,
                CreatedByName = t.CreatedBy.Name,
                AssignedToName = t.AssignedTo != null ? t.AssignedTo.Name : null,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<TicketDetailDto?> GetByIdAsync(int ticketId, int userId, UserRole role)
    {
        var ticket = await _db.Tickets
            .AsNoTracking() //we are only fetching data, so tracking overhead is reduced
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Include(t => t.Comments).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket == null || !CanAccess(ticket, userId, role))
            return null;

        return new TicketDetailDto
        {
            Id = ticket.Id,
            Subject = ticket.Subject,
            Description = ticket.Description,
            Category = ticket.Category,
            Priority = ticket.Priority,
            Status = ticket.Status,
            CreatedByName = ticket.CreatedBy.Name,
            AssignedToName = ticket.AssignedTo?.Name,
            CreatedAt = ticket.CreatedAt,
            ResolvedAt = ticket.ResolvedAt,
            Comments = ticket.Comments
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CommentResponseDto
                {
                    Id = c.Id,
                    UserId = c.UserId,
                    UserName = c.User.Name,
                    UserRole = c.User.Role.ToString(),
                    Message = c.Message,
                    WasAiSuggested = c.WasAiSuggested,
                    CreatedAt = c.CreatedAt
                })
                .ToList()
        };
    }

    public async Task<bool> AssignAsync(int ticketId, int agentId)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        var agent = await _db.Users.FirstOrDefaultAsync(u => u.Id == agentId && u.Role == UserRole.Agent);

        if (ticket == null || agent == null)
            return false;

        ticket.AssignedToId = agentId;
        await _db.SaveChangesAsync();
        await _notifier.NotifyTicketAssignedAsync(ticketId, ticket.Subject, agentId);
        return true;
    }

    public async Task<bool> UpdateStatusAsync(int ticketId, int userId, UserRole role, TicketStatus status)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null || !CanAccess(ticket, userId, role))
            return false;

        ticket.Status = status;

        if (status == TicketStatus.Resolved)
            ticket.ResolvedAt = DateTime.UtcNow;
        else if (status == TicketStatus.Open || status == TicketStatus.InProgress)
            ticket.ResolvedAt = null;

        await _db.SaveChangesAsync();
        await _notifier.NotifyStatusChangedAsync(ticketId, status.ToString(), ticket.CreatedById, ticket.AssignedToId);
        return true;
    }

    public async Task<CommentResponseDto?> AddCommentAsync(int ticketId, int userId, UserRole role, AddCommentDto dto)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null || !CanAccess(ticket, userId, role))
            return null;

        var comment = new TicketComment
        {
            TicketId = ticketId,
            UserId = userId,
            Message = dto.Message,
            WasAiSuggested = dto.WasAiSuggested && role != UserRole.Customer
        };

        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync();

        var user = await _db.Users.FindAsync(userId);

        var response = new CommentResponseDto
        {
            Id = comment.Id,
            UserId = userId,
            UserName = user!.Name,
            UserRole = user.Role.ToString(),
            Message = comment.Message,
            WasAiSuggested = comment.WasAiSuggested,
            CreatedAt = comment.CreatedAt
        };

        await _notifier.NotifyCommentAddedAsync(ticketId, response);
        return response;
    }

    // Access rule: Admin sab dekhe, Agent sirf assigned, Customer sirf apne
    private static bool CanAccess(Ticket ticket, int userId, UserRole role)
    {
        return role switch
        {
            UserRole.Admin => true,
            UserRole.Agent => ticket.AssignedToId == userId,
            UserRole.Customer => ticket.CreatedById == userId,
            _ => false
        };
    }

    public async Task<string?> SuggestReplyAsync(int ticketId, int userId, UserRole role)
    {
        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket == null || !CanAccess(ticket, userId, role))
            return null;

        var allArticles = await _db.KnowledgeBaseArticles.AsNoTracking().ToListAsync();
        var relevant = FindRelevantArticles(ticket.Subject + " " + ticket.Description, allArticles);

        return await _gemini.SuggestReplyAsync(ticket.Subject, ticket.Description, relevant);
    }

    // Simple keyword matching: ticket ke words jis article mein sabse zyada milen, top 3 le lo
    private static List<KnowledgeBaseArticle> FindRelevantArticles(string ticketText, List<KnowledgeBaseArticle> articles)
    {
        var words = ticketText.ToLower()
            .Split(new[] { ' ', ',', '.', '?', '!', '\n', '-', ':' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .Distinct()
            .ToList();

        return articles
            .Select(a => new
            {
                Article = a,
                Score = words.Count(w => (a.Title + " " + a.Content).ToLower().Contains(w))
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(3)
            .Select(x => x.Article)
            .ToList();
    }
}