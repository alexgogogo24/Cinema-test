using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Dapper;
using Microsoft.Data.SqlClient;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        // GET api/users/role/5
        [HttpGet("role/{userId:int}")]
        public async Task<ActionResult<string>> GetRole(int userId)
        {
            var role = await RoleService.GetUserRoleFromDbAsync(userId);
            return Ok(role.ToString());
        }

        // POST api/users/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (req == null ||
                string.IsNullOrWhiteSpace(req.Login) ||
                string.IsNullOrWhiteSpace(req.Password) ||
                string.IsNullOrWhiteSpace(req.Email) ||
                string.IsNullOrWhiteSpace(req.FullName))
            {
                return BadRequest(new { error = "Заполните все обязательные поля." });
            }

            if (req.Password.Length < 6)
            {
                return BadRequest(new { error = "Пароль должен содержать минимум 6 символов." });
            }

            try
            {
                await DbInitializer.EnsureSeededAsync();

                using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
                await connection.OpenAsync();

                var exists = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM dbo.Users WHERE login = @Login",
                    new { Login = req.Login.Trim() });

                if (exists > 0)
                    return BadRequest(new { error = $"Логин '{req.Login}' уже занят." });

                // role_id клиента (обычно 1), bonus_level_id Базовый (обычно 1)
                int roleId = await connection.ExecuteScalarAsync<int?>(@"
                    SELECT TOP 1 id FROM dbo.Roles 
                    WHERE LOWER(name) IN (N'клиент', N'client', N'пользователь', N'user')")
                    ?? await connection.ExecuteScalarAsync<int?>("SELECT TOP 1 id FROM dbo.Roles ORDER BY id")
                    ?? 1;

                int bonusLevelId = await connection.ExecuteScalarAsync<int?>(@"
                    SELECT TOP 1 id FROM dbo.BonusLevels 
                    WHERE LOWER(name) LIKE N'%базов%'")
                    ?? await connection.ExecuteScalarAsync<int?>("SELECT TOP 1 id FROM dbo.BonusLevels ORDER BY id")
                    ?? 1;

                var passwordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);

                await connection.ExecuteAsync(@"
                    INSERT INTO dbo.Users 
                        (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_card, bonus_level_id)
                    VALUES 
                        (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusCard, @BonusLevelId)",
                    new
                    {
                        Login = req.Login.Trim(),
                        Email = req.Email.Trim(),
                        PasswordHash = passwordHash,
                        FullName = req.FullName.Trim(),
                        Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim(),
                        RoleId = roleId,
                        RegDate = DateTime.Today,
                        BonusCard = "CARD-" + DateTime.Now.Ticks.ToString().Substring(10) + " (Базовый)",
                        BonusLevelId = bonusLevelId
                    });

                return Ok(new { message = "Регистрация успешна." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Ошибка регистрации: " + ex.Message });
            }
        }
        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserProfileDto>> GetProfile(int id)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
        SELECT 
            u.id AS Id,
            u.login AS Login,
            u.email AS Email,
            u.full_name AS FullName,
            u.phone AS Phone,
            u.role_id AS RoleId,
            ISNULL(r.name, N'') AS RoleName,
            u.bonus_card AS BonusCard,
            u.bonus_level_id AS BonusLevelId,
            ISNULL(bl.name, N'') AS BonusLevelName,
            u.registration_date AS RegistrationDate
        FROM dbo.Users u
        LEFT JOIN dbo.Roles r ON r.id = u.role_id
        LEFT JOIN dbo.BonusLevels bl ON bl.id = u.bonus_level_id
        WHERE u.id = @Id";

            var profile = await connection.QueryFirstOrDefaultAsync<UserProfileDto>(sql, new { Id = id });
            if (profile == null) return NotFound();
            return Ok(profile);
        }
    }

    public class RegisterRequest
    {
        public string Login { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
    }
}