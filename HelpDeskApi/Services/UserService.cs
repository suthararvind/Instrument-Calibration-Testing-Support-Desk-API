using HelpDeskApi.Data;
using HelpDeskApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDeskApi.Services
{

    public class AgentDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public interface IUserService
    {
        Task<List<AgentDto>> GetAgentsAsync();
    }

    public class UserService : IUserService
    {
        private readonly AppDbContext _db;

        public UserService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<AgentDto>> GetAgentsAsync()
        {
            return await _db.Users
                .AsNoTracking()
                .Where(u => u.Role == UserRole.Agent)
                .OrderBy(u => u.Name)
                .Select(u => new AgentDto { Id = u.Id, Name = u.Name })
                .ToListAsync();
        }
    }
}
