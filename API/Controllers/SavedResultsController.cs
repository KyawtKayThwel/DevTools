using API.Models;
using API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SavedResultsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IToolResultRepository _repository;

        public SavedResultsController(AppDbContext db, IToolResultRepository repository)
        {
            _db = db;
            _repository = repository;
        }

        [HttpGet]
        public async Task<IActionResult> GetMine()
        {
            var user = await ResolveUserAsync();
            if (user == null)
            {
                return Unauthorized(new { error = "Login is required." });
            }

            var items = _repository.GetByUserId(user.Id)
                .Select(x => new
                {
                    x.Id,
                    x.ToolType,
                    x.Title,
                    x.Input,
                    x.Output,
                    x.CreatedAt
                });

            return Ok(items);
        }

        [HttpPost]
        public async Task<IActionResult> Save([FromBody] SaveResultRequest request)
        {
            var user = await ResolveUserAsync();
            if (user == null)
            {
                return Unauthorized(new { error = "Login is required to save results." });
            }

            var toolType = (request.ToolType ?? string.Empty).Trim();
            if (toolType.Length == 0)
            {
                return BadRequest(new { error = "ToolType is required." });
            }

            var item = new ToolResult
            {
                UserId = user.Id,
                ToolType = toolType,
                Title = (request.Title ?? string.Empty).Trim(),
                Input = request.Input ?? string.Empty,
                Output = request.Output ?? string.Empty,
                CreatedAt = DateTime.UtcNow
            };

            _repository.Add(item);

            return Ok(new
            {
                item.Id,
                item.ToolType,
                item.Title,
                item.CreatedAt
            });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await ResolveUserAsync();
            if (user == null)
            {
                return Unauthorized(new { error = "Login is required." });
            }

            var item = _repository.GetById(id);
            if (item == null || item.UserId != user.Id)
            {
                return NotFound(new { error = "Saved result not found." });
            }

            _repository.Delete(id);
            return Ok(new { success = true });
        }

        private async Task<User?> ResolveUserAsync()
        {
            var token = ExtractBearerToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var session = await _db.AuthSessions
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Token == token);

            return session?.User;
        }

        private string ExtractBearerToken()
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                return string.Empty;
            }

            return authHeader[7..].Trim();
        }
    }

    public class SaveResultRequest
    {
        public string ToolType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Input { get; set; } = string.Empty;
        public string Output { get; set; } = string.Empty;
    }
}
