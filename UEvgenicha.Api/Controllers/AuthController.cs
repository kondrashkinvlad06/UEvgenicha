
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using UEvgenicha.Api.Security;
using Microsoft.AspNetCore.Identity;
using UEvgenicha.Api.Data;
using UEvgenicha.Api.Models;
using Npgsql;

namespace UEvgenicha.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly Database _database;
        private readonly SessionStore _sessions;

        private readonly PasswordHasher<User> _hasher =
            new();

        public AuthController(Database database, SessionStore sessions)
        {
            _database = database;
            _sessions = sessions;
        }

        [HttpPost("register")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register(
            RegisterRequest request)
        {
            if (!Request.IsHttps) return BadRequest(new { message = "Требуется HTTPS." });
            var user = new User
            {
                Name = request.Name.Replace("\0", "").Trim(),
                Email = request.Email.Replace("\0", "")
    .Trim().ToLowerInvariant(),
                Role = "customer"
            };

            if (user.Name.Length < 2)
            {
                return BadRequest(new
                {
                    message = "Введите корректное имя."
                });
            }

            user.PasswordHash = _hasher.HashPassword(
                user, request.Password);

            await using var connection =
                _database.GetConnection();

            await connection.OpenAsync();

            const string sql = @"
                INSERT INTO users
                    (name, email, password_hash, role)
                VALUES
                    (@name, @email, @password, @role)
                RETURNING id";

            await using var command =
                new NpgsqlCommand(sql, connection);

            command.Parameters.AddWithValue(
                "name", user.Name);

            command.Parameters.AddWithValue(
                "email", user.Email);

            command.Parameters.AddWithValue(
                "password", user.PasswordHash);

            command.Parameters.AddWithValue(
                "role", user.Role);

            try
            {
                user.Id = (long)
                    (await command.ExecuteScalarAsync())!;
            }
            catch (PostgresException ex)
                when (ex.SqlState == "23505")
            {
                return Conflict(new
                {
                    message = "Такая почта уже зарегистрирована."
                });
            }

            return Ok(new
            {
                message = "Регистрация прошла успешно.",
                id = user.Id,
                name = user.Name,
                email = user.Email,
                role = user.Role
            });
        }
        [HttpPost("login")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            if (!Request.IsHttps) return BadRequest(new { message = "Требуется HTTPS." });
            await using var connection = _database.GetConnection();
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                "SELECT id, name, email, password_hash, role FROM users WHERE email=@email", connection);
            command.Parameters.AddWithValue("email", request.Email.Trim().ToLowerInvariant());
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return Unauthorized(new { message = "Неверная почта или пароль." });
            var user = new User { Id = reader.GetInt64(0), Name = reader.GetString(1), Email = reader.GetString(2),
                PasswordHash = reader.GetString(3), Role = reader.GetString(4) };
            if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
                return Unauthorized(new { message = "Неверная почта или пароль." });
            return Ok(new { id = user.Id, name = user.Name, email = user.Email, role = user.Role,
                token = _sessions.Create(user.Id) });
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me() => Ok(new {
            id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            name = User.Identity!.Name,
            email = User.FindFirstValue(ClaimTypes.Email),
            role = User.FindFirstValue(ClaimTypes.Role)
        });

        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            _sessions.Remove(Request.Headers.Authorization.ToString()[7..].Trim());
            return NoContent();
        }
    }
}
