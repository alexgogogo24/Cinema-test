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
    public static class ExcelImporter
    {
        public static async Task RunAllImports(string folderPath)
        {
            Console.WriteLine("Начало импорта данных...");

            // Гарантируем, что справочники Roles и BonusLevels заполнены
            await DbInitializer.EnsureSeededAsync();

            await ImportUsers(Path.Combine(folderPath, "Cinema_Users_import.xlsx"));
            await ImportMoviesAndSessions(Path.Combine(folderPath, "Cinema_Movies_Sessions_import.xlsx"));
            await ImportTickets(Path.Combine(folderPath, "Cinema_Tickets_import.xlsx"));

            Console.WriteLine("Импорт завершен!");
        }

        // ================== ПОЛЬЗОВАТЕЛИ ==================
        private static async Task ImportUsers(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException($"Файл не найден: {filePath}");

            // Гарантируем наличие справочников до начала транзакции
            await DbInitializer.EnsureSeededAsync();

            using var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheet(1);
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;

            if (lastRow < 2) return;

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Кеш уже существующих логинов — чтобы не дублировать пользователей при повторном запуске
                var existingLogins = (await connection.QueryAsync<string>(
                    "SELECT login FROM dbo.Users", transaction: transaction))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int inserted = 0, skipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var login = worksheet.Cell(row, 1).GetValue<string>();
                    if (string.IsNullOrWhiteSpace(login)) continue;

                    if (existingLogins.Contains(login))
                    {
                        Console.WriteLine($"[Users] Пропуск: пользователь '{login}' уже существует (строка {row}).");
                        skipped++;
                        continue;
                    }

                    var email = worksheet.Cell(row, 2).GetValue<string>();
                    var passwordHash = worksheet.Cell(row, 3).GetValue<string>();
                    var fullName = worksheet.Cell(row, 4).GetValue<string>();
                    var phone = worksheet.Cell(row, 5).GetValue<string>();
                    var roleName = worksheet.Cell(row, 6).GetValue<string>();

                    var regDate = SafeGetDateTime(worksheet.Cell(row, 7)) ?? DateTime.Now;

                    var cardLevel = worksheet.Cell(row, 8).GetValue<string>();

                    // 1 — клиент, 2 — администратор, 3 — кассир
                    var roleId = GetRoleId(roleName);
                    var bonusLevelId = GetCardLevelId(cardLevel);

                    await connection.ExecuteAsync(@"
                        INSERT INTO dbo.Users (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_level_id)
                        VALUES (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @CardLevelId)",
                        new
                        {
                            Login = login,
                            Email = email,
                            PasswordHash = passwordHash,
                            FullName = fullName,
                            Phone = phone,
                            RoleId = roleId,
                            RegDate = regDate,
                            CardLevelId = bonusLevelId
                        }, transaction);

                    existingLogins.Add(login);
                    inserted++;
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Users] Готово. Вставлено: {inserted}, пропущено: {skipped}.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static int GetRoleId(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
                return 1; // по умолчанию — клиент

            var name = roleName.Trim().ToLowerInvariant();

            if (name.Contains("админ") || name.Contains("admin"))
                return 2;

            if (name.Contains("касс") || name.Contains("cashier") || name.Contains("менеджер"))
                return 3;

            if (name.Contains("клиент") || name.Contains("client") || name.Contains("пользователь") || name.Contains("user"))
                return 1;

            Console.WriteLine($"[Users] Неизвестная роль '{roleName}', назначается 'клиент' (role_id=1).");
            return 1;
        }

        // ================== ФИЛЬМЫ И СЕАНСЫ ==================
        private static async Task ImportMoviesAndSessions(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException($"Файл не найден: {filePath}");

            using var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheet(1);
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;

            if (lastRow < 2) return;

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Кеш фильмов: Title -> Id
                var movieCache = (await connection.QueryAsync<(string Title, int Id)>(
                        "SELECT title, id FROM dbo.Movies", transaction: transaction))
                    .ToDictionary(x => x.Title, x => x.Id, StringComparer.OrdinalIgnoreCase);

                // Кеш залов: Name -> Id
                var hallCache = (await connection.QueryAsync<(string Name, int Id)>(
                        "SELECT name, id FROM dbo.Halls", transaction: transaction))
                    .ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);

                int sessionsInserted = 0, sessionsSkipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var title = worksheet.Cell(row, 1).GetValue<string>();
                    if (string.IsNullOrWhiteSpace(title)) continue;

                    var duration = worksheet.Cell(row, 3).GetValue<int>();
                    var rating = worksheet.Cell(row, 4).GetValue<string>();
                    var description = worksheet.Cell(row, 6).GetValue<string>();
                    var posterUrl = worksheet.Cell(row, 7).GetValue<string>();

                    var hallName = worksheet.Cell(row, 8).GetValue<string>();
                    var sessionDate = SafeGetDateTime(worksheet.Cell(row, 9));
                    var basePrice = worksheet.Cell(row, 10).GetValue<decimal>();
                    var vipPrice = worksheet.Cell(row, 11).GetValue<decimal>();

                    if (sessionDate == null)
                    {
                        Console.WriteLine($"[Sessions] Строка {row}: некорректная дата сеанса. Пропуск.");
                        sessionsSkipped++;
                        continue;
                    }

                    // Фильм: берём из кеша или создаём
                    if (!movieCache.TryGetValue(title, out int movieId))
                    {
                        movieId = await connection.QueryFirstAsync<int>(@"
                            INSERT INTO dbo.Movies (title, duration_min, age_rating, description, poster_url) 
                            VALUES (@Title, @Duration, @Rating, @Description, @PosterUrl);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);",
                            new
                            {
                                Title = title,
                                Duration = duration,
                                Rating = rating,
                                Description = description,
                                PosterUrl = posterUrl
                            }, transaction);

                        movieCache[title] = movieId;
                    }

                    // Зал: ищем по имени
                    if (string.IsNullOrWhiteSpace(hallName) || !hallCache.TryGetValue(hallName, out int hallId) || hallId == 0)
                    {
                        Console.WriteLine($"[Sessions] Строка {row}: зал '{hallName}' не найден в БД. Пропуск.");
                        sessionsSkipped++;
                        continue;
                    }

                    // Проверка на дубликат сеанса (тот же фильм + зал + дата + время)
                    var existingSessionId = await connection.QueryFirstOrDefaultAsync<int?>(@"
                        SELECT id FROM dbo.Sessions 
                        WHERE movie_id = @MovieId AND hall_id = @HallId 
                          AND CAST(session_date AS date) = @SessionDate 
                          AND start_time = @StartTime",
                        new
                        {
                            MovieId = movieId,
                            HallId = hallId,
                            SessionDate = sessionDate.Value.Date,
                            StartTime = sessionDate.Value.TimeOfDay
                        }, transaction);

                    if (existingSessionId.HasValue)
                    {
                        Console.WriteLine($"[Sessions] Строка {row}: сеанс уже существует (id={existingSessionId}). Пропуск.");
                        sessionsSkipped++;
                        continue;
                    }

                    await connection.ExecuteAsync(@"
                        INSERT INTO dbo.Sessions (movie_id, hall_id, session_date, start_time, base_price, vip_price)
                        VALUES (@MovieId, @HallId, @SessionDate, @StartTime, @BasePrice, @VipPrice)",
                        new
                        {
                            MovieId = movieId,
                            HallId = hallId,
                            SessionDate = sessionDate.Value.Date,
                            StartTime = sessionDate.Value.TimeOfDay,
                            BasePrice = basePrice,
                            VipPrice = vipPrice
                        }, transaction);

                    sessionsInserted++;
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Sessions] Готово. Добавлено сеансов: {sessionsInserted}, пропущено: {sessionsSkipped}.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ================== БИЛЕТЫ ==================
        private static async Task ImportTickets(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException($"Файл не найден: {filePath}");

            using var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheet(1);
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;

            if (lastRow < 2) return;

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Кеш пользователей: Login -> Id
                var userCache = (await connection.QueryAsync<(string Login, int Id)>(
                        "SELECT login, id FROM dbo.Users", transaction: transaction))
                    .ToDictionary(x => x.Login, x => x.Id, StringComparer.OrdinalIgnoreCase);

                // Кеш сеансов: ключ "title|hall|yyyy-MM-dd|HH:mm:ss" -> session_id
                var sessionCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                var sessionRows = await connection.QueryAsync<SessionRow>(@"
                    SELECT s.id AS Id, m.title AS Title, h.name AS Hall, 
                           s.session_date AS SessionDate, s.start_time AS StartTime
                    FROM dbo.Sessions s
                    JOIN dbo.Movies m ON s.movie_id = m.id
                    JOIN dbo.Halls h ON s.hall_id = h.id", transaction: transaction);

                foreach (var s in sessionRows)
                {
                    var key = BuildSessionKey(s.Title, s.Hall, s.SessionDate.Date, s.StartTime);
                    sessionCache[key] = s.Id;
                }

                int ticketsInserted = 0, ticketsSkipped = 0, rowsSkipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var orderIdStr = worksheet.Cell(row, 1).GetValue<string>();
                    var userLogin = worksheet.Cell(row, 2).GetValue<string>();
                    var film = worksheet.Cell(row, 4).GetValue<string>();
                    var hall = worksheet.Cell(row, 5).GetValue<string>();
                    var dateTime = SafeGetDateTime(worksheet.Cell(row, 6));
                    var seatsRaw = worksheet.Cell(row, 7).GetValue<string>();
                    var count = worksheet.Cell(row, 8).GetValue<int>();
                    var total = worksheet.Cell(row, 9).GetValue<decimal>();

                    if (dateTime == null)
                    {
                        Console.WriteLine($"[Tickets] Строка {row}: некорректная дата. Пропуск.");
                        rowsSkipped++;
                        continue;
                    }

                    // Защита от деления на ноль
                    if (count <= 0)
                    {
                        Console.WriteLine($"[Tickets] Строка {row}: count={count}. Пропуск.");
                        rowsSkipped++;
                        continue;
                    }

                    // Пользователь из кеша
                    if (string.IsNullOrWhiteSpace(userLogin) || !userCache.TryGetValue(userLogin, out int userId) || userId == 0)
                    {
                        Console.WriteLine($"[Tickets] Строка {row}: пользователь '{userLogin}' не найден. Пропуск.");
                        rowsSkipped++;
                        continue;
                    }

                    // Сеанс: сначала точное совпадение (фильм + зал + дата + время)
                    int sessionId = 0;
                    var key = BuildSessionKey(film, hall, dateTime.Value.Date, dateTime.Value.TimeOfDay);
                    sessionCache.TryGetValue(key, out sessionId);

                    // Запасной вариант: если время в билете не указано (00:00:00) — ищем по дате
                    if (sessionId == 0)
                    {
                        var matches = (await connection.QueryAsync<int>(@"
                            SELECT s.id FROM dbo.Sessions s
                            JOIN dbo.Movies m ON s.movie_id = m.id
                            JOIN dbo.Halls h ON s.hall_id = h.id
                            WHERE m.title = @Film AND h.name = @Hall 
                              AND CAST(s.session_date AS date) = @Date",
                            new { Film = film, Hall = hall, Date = dateTime.Value.Date }, transaction)).ToList();

                        if (matches.Count == 1)
                        {
                            sessionId = matches[0];
                        }
                        else if (matches.Count > 1)
                        {
                            Console.WriteLine($"[Tickets] Строка {row}: найдено {matches.Count} сеансов для '{film}' в зале '{hall}' на {dateTime:dd.MM.yyyy}, время в билете не указано — невозможно однозначно определить сеанс. Пропуск.");
                            rowsSkipped++;
                            continue;
                        }
                    }

                    if (sessionId == 0)
                    {
                        Console.WriteLine($"[Tickets] Строка {row}: сеанс для '{film}' в зале '{hall}' на {dateTime:dd.MM.yyyy HH:mm} не найден. Пропуск.");
                        rowsSkipped++;
                        continue;
                    }

                    var seats = ParseSeats(seatsRaw, count);
                    var price = Math.Round(total / count, 2); // округление копеек

                    foreach (var seat in seats)
                    {
                        // Пропуск дубликата билета (при повторном запуске импорта)
                        var exists = await connection.ExecuteScalarAsync<int>(@"
                            SELECT COUNT(1) FROM dbo.Tickets 
                            WHERE order_id = @OrderId AND session_id = @SessionId 
                              AND row_number = @Row AND seat_number = @Seat",
                            new
                            {
                                OrderId = orderIdStr,
                                SessionId = sessionId,
                                Row = seat.Row,
                                Seat = seat.Seat
                            }, transaction);

                        if (exists > 0)
                        {
                            ticketsSkipped++;
                            continue;
                        }

                        await connection.ExecuteAsync(@"
                            INSERT INTO dbo.Tickets (order_id, user_id, session_id, row_number, seat_number, price)
                            VALUES (@OrderId, @UserId, @SessionId, @Row, @Seat, @Price)",
                            new
                            {
                                OrderId = orderIdStr,
                                UserId = userId,
                                SessionId = sessionId,
                                Row = seat.Row,
                                Seat = seat.Seat,
                                Price = price
                            }, transaction);

                        ticketsInserted++;
                    }
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Tickets] Готово. Вставлено билетов: {ticketsInserted}, пропущено дубликатов: {ticketsSkipped}, строк пропущено: {rowsSkipped}.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ================== ВСПОМОГАТЕЛЬНОЕ ==================
        private class SessionRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Hall { get; set; }
            public DateTime SessionDate { get; set; }
            public TimeSpan StartTime { get; set; }
        }

        private static string BuildSessionKey(string film, string hall, DateTime date, TimeSpan time)
        {
            return $"{(film ?? "").Trim()}|{(hall ?? "").Trim()}|{date:yyyy-MM-dd}|{time:hh\\:mm\\:ss}";
        }

        /// <summary>Безопасное чтение даты из ячейки (не бросает исключений).</summary>
        private static DateTime? SafeGetDateTime(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return null;

            try
            {
                if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime();

                if (cell.DataType == XLDataType.Number)
                    return cell.GetDateTime(); // Excel-серийная дата

                if (cell.DataType == XLDataType.Text)
                {
                    var text = cell.GetString()?.Trim();
                    if (DateTime.TryParse(text, out var dt)) return dt;
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

        private static List<(int Row, int Seat)> ParseSeats(string cellValue, int count)
        {
            var result = new List<(int, int)>();
            if (count <= 0) return result;

            // Если строка пустая — всё равно возвращаем count мест-заглушек, чтобы count совпадал
            if (string.IsNullOrWhiteSpace(cellValue))
            {
                for (int i = 0; i < count; i++) result.Add((1, 1 + i));
                return result;
            }

            var bracketIndex = cellValue.IndexOf('(');
            string rangePart = bracketIndex >= 0 ? cellValue.Substring(0, bracketIndex) : cellValue;
            rangePart = rangePart.Trim();

            var parts = rangePart.Split('-',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 2
                && int.TryParse(parts[0], out int startRow)
                && int.TryParse(parts[1], out int startSeat))
            {
                for (int i = 0; i < count; i++)
                    result.Add((startRow, startSeat + i));
                return result;
            }

            if (parts.Length == 1 && int.TryParse(parts[0], out int row))
            {
                for (int i = 0; i < count; i++)
                    result.Add((row, row + i));
                return result;
            }

            // Не смогли распарсить — предупреждение и count мест-заглушек
            Console.WriteLine($"[Seats] Предупреждение: не удалось распарсить '{cellValue}'. Используются значения по умолчанию (ряд 1, места 1..{count}).");
            for (int i = 0; i < count; i++)
                result.Add((1, 1 + i));

            return result;
        }

        private static int GetCardLevelId(string cardName)
        {
            if (string.IsNullOrEmpty(cardName)) return 1;
            if (cardName.Contains("Базовый", StringComparison.OrdinalIgnoreCase)) return 1;
            if (cardName.Contains("Серебряный", StringComparison.OrdinalIgnoreCase)) return 2;
            if (cardName.Contains("Золотой", StringComparison.OrdinalIgnoreCase)) return 3;
            return 1;
        }
    }
}