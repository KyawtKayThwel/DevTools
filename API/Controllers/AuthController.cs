using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AuthController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var username = (request.Username ?? string.Empty).Trim();
            var password = request.Password ?? string.Empty;

            if (username.Length < 3)
            {
                return BadRequest(new { error = "Username must be at least 3 characters." });
            }

            if (password.Length < 6)
            {
                return BadRequest(new { error = "Password must be at least 6 characters." });
            }

            var exists = await _db.Users.AnyAsync(x => x.Username.ToLower() == username.ToLower());
            if (exists)
            {
                return Conflict(new { error = "Username already exists." });
            }

            var user = new User
            {
                Username = username,
                PasswordHash = HashPassword(password)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var token = await CreateSessionAsync(user.Id);

            return Ok(new
            {
                token,
                user = new { id = user.Id, username = user.Username }
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var username = (request.Username ?? string.Empty).Trim();
            var password = request.Password ?? string.Empty;

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Username.ToLower() == username.ToLower());
            if (user == null || user.PasswordHash != HashPassword(password))
            {
                return Unauthorized(new { error = "Invalid username or password." });
            }

            var token = await CreateSessionAsync(user.Id);

            return Ok(new
            {
                token,
                user = new { id = user.Id, username = user.Username }
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var token = ExtractBearerToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                return Unauthorized(new { error = "Missing token." });
            }

            var session = await _db.AuthSessions.FirstOrDefaultAsync(x => x.Token == token);
            if (session != null)
            {
                _db.AuthSessions.Remove(session);
                await _db.SaveChangesAsync();
            }

            return Ok(new { success = true });
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var user = await ResolveUserFromTokenAsync();
            if (user == null)
            {
                return Unauthorized(new { error = "Unauthorized." });
            }

            return Ok(new { id = user.Id, username = user.Username });
        }

        private async Task<User?> ResolveUserFromTokenAsync()
        {
            var token = ExtractBearerToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var session = await _db.AuthSessions.Include(x => x.User).FirstOrDefaultAsync(x => x.Token == token);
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

        private async Task<string> CreateSessionAsync(int userId)
        {
            var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                .Replace("=", string.Empty)
                .Replace("+", "-")
                .Replace("/", "_");

            _db.AuthSessions.Add(new AuthSession
            {
                UserId = userId,
                Token = token
            });

            await _db.SaveChangesAsync();
            return token;
        }

        private static string HashPassword(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes);
        }
    }

    public class RegisterRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
