using Dapper;
using DocumentFormat.OpenXml.Math;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Cinema
{
    using global::Cinema.Cinema;
    using Microsoft.Extensions.Configuration;
    using System;
    using System.IO;

    namespace Cinema
    {
        public static class DbConnectionFactory
        {
            private static readonly string _connString;

            static DbConnectionFactory()
            {
                var jsonPath = FindAppSettingsPath();
                if (jsonPath == null)
                    throw new Exception(
                        "appsettings.json не найден ни в папке запуска, ни вверх по папкам проекта.\n" +
                        $"Папка запуска: {AppContext.BaseDirectory}");

                var config = new ConfigurationBuilder()
                    .SetBasePath(Path.GetDirectoryName(jsonPath))
                    .AddJsonFile(Path.GetFileName(jsonPath), optional: false, reloadOnChange: false)
                    .Build();

                _connString = config.GetConnectionString("CinemaDb");
                if (string.IsNullOrEmpty(_connString))
                    throw new Exception($"Строка подключения 'CinemaDb' не найдена в {jsonPath}");

                AppSettingsPath = jsonPath;
            }

            public static string ConnectionString => _connString;
            public static string AppSettingsPath { get; private set; }

            private static string FindAppSettingsPath()
            {
                foreach (var startDir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                {
                    var dir = new DirectoryInfo(startDir);
                    for (int i = 0; i < 7 && dir != null; i++)
                    {
                        var candidate = Path.Combine(dir.FullName, "appsettings.json");
                        if (File.Exists(candidate)) return candidate;
                        dir = dir.Parent;
                    }
                }
                return null;
            }
        }
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public int BonusLevelId { get; set; }
    }

    public static class UserSession
    {
        public static int UserId { get; set; }
        public static string Login { get; set; }
        public static string FullName { get; set; }
        public static int RoleId { get; set; }
        public static int BonusLevelId { get; set; }
        public static bool IsGuest { get; set; }

        public static void SetGuest()
        {
            UserId = 0;
            Login = "guest";
            FullName = "Гость";
            RoleId = 0;
            BonusLevelId = 1;
            IsGuest = true;
        }

        public static void Clear()
        {
            UserId = 0;
            Login = null;
            FullName = null;
            RoleId = 0;
            BonusLevelId = 0;
            IsGuest = false;
        }
    }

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

                // ВНИМАНИЕ: если пароли в БД хэшируются — замените сравнение (см. ниже)
                bool passwordOk = false;
                try
                {
                    passwordOk = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
                }
                catch
                {
                    // На случай, если в БД лежит не BCrypt-хэш (старые записи)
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
