using API.Models;
using System.Collections.Generic;
using System.Linq;

namespace API.Repositories
{
    public class ToolResultRepository : IToolResultRepository
    {
        private readonly AppDbContext _context;

        public ToolResultRepository(AppDbContext context)
        {
            _context = context;
        }

        public IEnumerable<ToolResult> GetAll()
        {
            return _context.ToolResults.ToList();
        }

        public IEnumerable<ToolResult> GetByUserId(int userId)
        {
            return _context.ToolResults
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();
        }

        public ToolResult? GetById(int id)
        {
            return _context.ToolResults.Find(id);
        }

        public void Add(ToolResult toolResult)
        {
            _context.ToolResults.Add(toolResult);
            _context.SaveChanges();
        }

        public void Update(ToolResult toolResult)
        {
            _context.ToolResults.Update(toolResult);
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.ToolResults.Find(id);
            if (entity != null)
            {
                _context.ToolResults.Remove(entity);
                _context.SaveChanges();
            }
        }
    }
}
