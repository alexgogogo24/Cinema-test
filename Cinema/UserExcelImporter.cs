using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace Cinema
{
    public static class UserExcelImporter
    {
        private const string ExcelFileName = "Cinema_Users_import.xlsx";

        /// <summary>
        /// Находит Cinema_Users_import.xlsx и импортирует пользователей в dbo.Users.
        /// Если файл не передан — ищет рядом с .exe и вверх по папкам проекта.
        /// </summary>
        public static async Task<(int Inserted, int Skipped)> ImportAsync(string filePath = null)
        {
            string resolvedPath = string.IsNullOrWhiteSpace(filePath) ? FindExcelFile() : filePath;

            if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
                throw new FileNotFoundException($"Файл {ExcelFileName} не найден.", resolvedPath ?? ExcelFileName);

            // Гарантируем, что роли (1,2,3) и уровни карт (1,2,3) существуют
            try { await DbInitializer.EnsureSeededAsync(); } catch { /* если инициализатор недоступен — продолжаем */ }

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                using var workbook = new XLWorkbook(resolvedPath);
                var ws = workbook.Worksheet(1);
                var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

                if (lastRow < 2)
                    return (0, 0);

                // Кеш существующих логинов
                var existingLogins = (await connection.QueryAsync<string>(
                    "SELECT login FROM dbo.Users", transaction: transaction))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int inserted = 0;
                int skipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var login = ws.Cell(row, 1).GetString()?.Trim();
                    if (string.IsNullOrWhiteSpace(login))
                    {
                        skipped++;
                        continue;
                    }

                    if (existingLogins.Contains(login))
                    {
                        skipped++;
                        continue;
                    }

                    var email = ws.Cell(row, 2).GetString()?.Trim() ?? string.Empty;
                    var passwordHash = ws.Cell(row, 3).GetString()?.Trim() ?? string.Empty;
                    var fullName = ws.Cell(row, 4).GetString()?.Trim() ?? string.Empty;
                    var phone = ws.Cell(row, 5).GetString()?.Trim();
                    var roleRaw = ws.Cell(row, 6).GetString()?.Trim();

                    var regDate = SafeGetDateTime(ws.Cell(row, 7)) ?? DateTime.Now;

                    var bonusCard = ws.Cell(row, 8).GetString()?.Trim();

                    int roleId = MapRoleId(roleRaw);
                    int bonusLevelId = MapBonusLevelId(bonusCard);

                    await connection.ExecuteAsync(@"
                        INSERT INTO dbo.Users 
                            (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_card, bonus_level_id)
                        VALUES 
                            (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusCard, @BonusLevelId)",
                        new
                        {
                            Login = login,
                            Email = email,
                            PasswordHash = passwordHash,
                            FullName = fullName,
                            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
                            RoleId = roleId,
                            RegDate = regDate,
                            BonusCard = string.IsNullOrWhiteSpace(bonusCard) ? null : bonusCard,
                            BonusLevelId = bonusLevelId
                        }, transaction);

                    existingLogins.Add(login);
                    inserted++;
                }

                await transaction.CommitAsync();
                return (inserted, skipped);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Ищет файл Cinema_Users_import.xlsx рядом с exe, в корне проекта и в подпапках Data.
        /// </summary>
        public static string FindExcelFile()
        {
            foreach (var startDir in new[] { AppContext.BaseDirectory, AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(startDir);
                for (int i = 0; i < 8 && dir != null; i++)
                {
                    var direct = Path.Combine(dir.FullName, ExcelFileName);
                    if (File.Exists(direct)) return direct;

                    var inData = Path.Combine(dir.FullName, "Data", ExcelFileName);
                    if (File.Exists(inData)) return inData;

                    dir = dir.Parent;
                }
            }
            return null;
        }

        // 1 — клиент, 2 — администратор, 3 — кассир
        private static int MapRoleId(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return 1;

            var s = roleName.Trim().ToLowerInvariant();

            if (s.Contains("админ") || s.Contains("admin"))
                return 2;

            if (s.Contains("касс") || s.Contains("менеджер") || s.Contains("cashier"))
                return 3;

            return 1; // клиент / авторизованный клиент / по умолчанию
        }

        private static int MapBonusLevelId(string cardText)
        {
            if (string.IsNullOrWhiteSpace(cardText)) return 1;

            var s = cardText.ToLowerInvariant();
            if (s.Contains("золот")) return 3;
            if (s.Contains("серебр")) return 2;
            return 1; // Базовый
        }

        private static DateTime? SafeGetDateTime(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return null;
            try
            {
                if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime();
                if (cell.DataType == XLDataType.Number) return cell.GetDateTime();
                if (cell.DataType == XLDataType.Text)
                {
                    var text = cell.GetString()?.Trim();
                    if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                        return dt;
                    if (DateTime.TryParse(text, out dt))
                        return dt;
                }
            }
            catch { }
            return null;
        }
    }
}