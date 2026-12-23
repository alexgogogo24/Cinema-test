using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using Cinema.Shared;

namespace Cinema
{
    public static class AuthService
    {
        public static async Task<(bool Ok, string Error, UserDto User)> LoginAsync(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                return (false, "Введите логин и пароль.", null);

            try
            {
                using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
                await connection.OpenAsync();

                var user = await connection.QueryFirstOrDefaultAsync<UserDto>(@"
                    SELECT id AS Id, login AS Login, password_hash AS PasswordHash,
                           full_name AS FullName, role_id AS RoleId, bonus_level_id AS BonusLevelId
                    FROM dbo.Users
                    WHERE login = @Login",
                    new { Login = login });

                if (user == null)
                    return (false, "Пользователь с таким логином не найден.", null);

                bool passwordOk = false;
                try
                {
                    passwordOk = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
                }
                catch
                {
                    passwordOk = string.Equals(user.PasswordHash, password, StringComparison.Ordinal);
                }

                if (!passwordOk)
                    return (false, "Неверный пароль.", null);

                return (true, null, user);
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка подключения к БД: {ex.Message}", null);
            }
        }
    }
}