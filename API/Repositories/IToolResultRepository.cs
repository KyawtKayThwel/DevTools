using API.Models;
using System.Collections.Generic;

namespace API.Repositories
{
    public interface IToolResultRepository
    {
        IEnumerable<ToolResult> GetAll();
        IEnumerable<ToolResult> GetByUserId(int userId);
        ToolResult? GetById(int id);
        void Add(ToolResult toolResult);
        void Update(ToolResult toolResult);
        void Delete(int id);
    }
}
