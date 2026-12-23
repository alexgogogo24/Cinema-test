using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public class EmployeeItem
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public string Status
        {
            get
            {
                var name = (RoleName ?? string.Empty).ToLowerInvariant();
                if (RoleId == 2 || name.Contains("админ") || name.Contains("admin"))
                    return "admin";
                if (RoleId == 3 || name.Contains("касс") || name.Contains("менедж") || name.Contains("cashier"))
                    return "menedger";
                return "user";
            }
        }
    }

    public static class EmployeeRepository
    {
        /// <summary>
        /// Загружает сотрудников из dbo.Users (+ dbo.Roles).
        /// Если таблица пуста — подгружает из Cinema_Users_import.xlsx и сохраняет в БД.
        /// </summary>
        public static async Task<List<EmployeeItem>> GetEmployeesAsync(string search = null)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await DbInitializer.EnsureSeededAsync();

            const string sql = @"
                SELECT 
                    u.id AS Id,
                    u.login AS Login,
                    ISNULL(u.full_name, N'') AS FullName,
                    ISNULL(u.phone, N'') AS Phone,
                    ISNULL(u.role_id, 1) AS RoleId,
                    ISNULL(r.name, N'клиент') AS RoleName
                FROM dbo.Users u
                LEFT JOIN dbo.Roles r ON r.id = u.role_id
                ORDER BY u.id";

            var list = (await connection.QueryAsync<EmployeeItem>(sql)).ToList();

            if (list.Count == 0)
            {
                var excelPath = FindUsersExcelPath();
                if (excelPath != null)
                {
                    await ImportUsersFromExcelAsync(connection, excelPath);
                    list = (await connection.QueryAsync<EmployeeItem>(sql)).ToList();
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLowerInvariant();
                list = list.Where(x =>
                    (x.Login ?? string.Empty).ToLowerInvariant().Contains(s) ||
                    (x.FullName ?? string.Empty).ToLowerInvariant().Contains(s) ||
                    (x.Phone ?? string.Empty).ToLowerInvariant().Contains(s)).ToList();
            }

            return list;
        }

        /// <summary>
        /// Обновляет роль пользователя в dbo.Users (1 — клиент, 2 — админ, 3 — кассир/менеджер).
        /// </summary>
        public static async Task UpdateRoleAsync(int userId, string status)
        {
            int roleId = status switch
            {
                "admin" => 2,
                "menedger" => 3,
                _ => 1
            };

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await connection.ExecuteAsync(
                "UPDATE dbo.Users SET role_id = @RoleId WHERE id = @Id",
                new { RoleId = roleId, Id = userId });
        }

        private static async Task ImportUsersFromExcelAsync(SqlConnection connection, string filePath)
        {
            using var workbook = new XLWorkbook(filePath);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return;

            for (int row = 2; row <= lastRow; row++)
            {
                var login = ws.Cell(row, 1).GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(login)) continue;

                var exists = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM dbo.Users WHERE login = @Login",
                    new { Login = login });
                if (exists > 0) continue;

                var email = ws.Cell(row, 2).GetString()?.Trim();
                var hash = ws.Cell(row, 3).GetString()?.Trim();
                var fullName = ws.Cell(row, 4).GetString()?.Trim();
                var phone = ws.Cell(row, 5).GetString()?.Trim();
                var roleStr = (ws.Cell(row, 6).GetString()?.Trim() ?? string.Empty).ToLowerInvariant();
                var regDate = SafeGetDateTime(ws.Cell(row, 7)) ?? DateTime.Now;
                var bonusCard = ws.Cell(row, 8).GetString()?.Trim();

                int roleId = roleStr.Contains("админ") ? 2 :
                             (roleStr.Contains("касс") || roleStr.Contains("менедж")) ? 3 : 1;

                int bonusLevelId = bonusCard?.Contains("Серебряный", StringComparison.OrdinalIgnoreCase) == true ? 2 :
                                   bonusCard?.Contains("Золотой", StringComparison.OrdinalIgnoreCase) == true ? 3 : 1;

                await connection.ExecuteAsync(@"
                    INSERT INTO dbo.Users (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_card, bonus_level_id)
                    VALUES (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusCard, @BonusLevelId)",
                    new
                    {
                        Login = login,
                        Email = email,
                        PasswordHash = hash,
                        FullName = fullName,
                        Phone = phone,
                        RoleId = roleId,
                        RegDate = regDate,
                        BonusCard = bonusCard,
                        BonusLevelId = bonusLevelId
                    });
            }
        }

        private static DateTime? SafeGetDateTime(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return null;
            try
            {
                if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime();
                if (cell.DataType == XLDataType.Number) return cell.GetDateTime();
                if (cell.DataType == XLDataType.Text && DateTime.TryParse(cell.GetString()?.Trim(), out var dt)) return dt;
            }
            catch { }
            return null;
        }

        private static string FindUsersExcelPath()
        {
            const string fileName = "Cinema_Users_import.xlsx";
            foreach (var start in new[] { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                for (int i = 0; i < 8 && dir != null; i++)
                {
                    var direct = Path.Combine(dir.FullName, fileName);
                    if (File.Exists(direct)) return direct;

                    var inData = Path.Combine(dir.FullName, "Data", fileName);
                    if (File.Exists(inData)) return inData;

                    dir = dir.Parent;
                }
            }
            return null;
        }
    }
}
