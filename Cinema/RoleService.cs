using Cinema.Cinema;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;

namespace Cinema
{
    public enum UserRoleType
    {
        Guest = 0,
        Client = 1,
        Admin = 2,
        Cashier = 3
    }

    public class DbUserRoleInfo
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
    }

    public static class RoleService
    {
        /// <summary>
        /// Сверяет пользователя с БД (dbo.Users + dbo.Roles) и возвращает его роль.
        /// Для гостя или несуществующего пользователя возвращает UserRoleType.Guest.
        /// </summary>
        public static async Task<UserRoleType> GetUserRoleFromDbAsync(int userId)
        {
            if (userId <= 0)
                return UserRoleType.Guest;

            try
            {
                using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
                await connection.OpenAsync();

                var info = await connection.QueryFirstOrDefaultAsync<DbUserRoleInfo>(@"
                    SELECT 
                        u.id AS Id,
                        u.login AS Login,
                        u.role_id AS RoleId,
                        r.name AS RoleName
                    FROM dbo.Users u
                    LEFT JOIN dbo.Roles r ON r.id = u.role_id
                    WHERE u.id = @UserId",
                    new { UserId = userId });

                if (info == null)
                    return UserRoleType.Guest;

                var roleName = (info.RoleName ?? string.Empty).Trim().ToLowerInvariant();

                // Приоритетно ориентируемся на название роли из dbo.Roles
                if (roleName.Contains("админ") || roleName.Contains("admin"))
                    return UserRoleType.Admin;

                if (roleName.Contains("касс") || roleName.Contains("cashier") || roleName.Contains("менеджер"))
                    return UserRoleType.Cashier;

                if (roleName.Contains("клиент") || roleName.Contains("client") || roleName.Contains("пользователь") || roleName.Contains("user"))
                    return UserRoleType.Client;

                // Фолбэк по id из dbo.Roles (1 — клиент, 2 — администратор, 3 — кассир)
                return info.RoleId switch
                {
                    2 => UserRoleType.Admin,
                    3 => UserRoleType.Cashier,
                    1 => UserRoleType.Client,
                    _ => UserRoleType.Client
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[RoleService] Ошибка проверки роли в БД: " + ex.Message);
                return UserRoleType.Guest;
            }
        }
    }
}