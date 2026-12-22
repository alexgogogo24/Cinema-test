using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Globalization;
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
            await DbInitializer.EnsureSeededAsync();

            await ImportUsers(Path.Combine(folderPath, "Cinema_Users_import.xlsx"));
            await ImportMoviesAndSessions(Path.Combine(folderPath, "Cinema_Movies_Sessions_import.xlsx"));
            await ImportTickets(Path.Combine(folderPath, "Cinema_Tickets_import.xlsx"));

            Console.WriteLine("Импорт завершен!");
        }

        // ================== ФИЛЬМЫ И СЕАНСЫ ==================
        public static async Task ImportMoviesAndSessions(string filePath)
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
                    .ToDictionary(x => x.Title.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                // Кеш залов: Name -> Id
                var hallCache = (await connection.QueryAsync<(string Name, int Id)>(
                        "SELECT name, id FROM dbo.Halls", transaction: transaction))
                    .ToDictionary(x => x.Name.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                // Кеш жанров: Name -> Id
                var genreCache = (await connection.QueryAsync<(string Name, int Id)>(
                        "SELECT name, id FROM dbo.Genres", transaction: transaction))
                    .ToDictionary(x => x.Name.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                int moviesCreated = 0, moviesUpdated = 0, sessionsInserted = 0, sessionsSkipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var title = worksheet.Cell(row, 1).GetValue<string>()?.Trim();
                    if (string.IsNullOrWhiteSpace(title)) continue;

                    var genresRaw = worksheet.Cell(row, 2).GetValue<string>()?.Trim();
                    var duration = SafeGetInt(worksheet.Cell(row, 3));
                    var ageRating = worksheet.Cell(row, 4).GetValue<string>()?.Trim();
                    var directorAndCast = worksheet.Cell(row, 5).GetValue<string>()?.Trim();
                    var description = worksheet.Cell(row, 6).GetValue<string>()?.Trim();
                    var posterUrl = worksheet.Cell(row, 7).GetValue<string>()?.Trim();

                    var hallRaw = worksheet.Cell(row, 8).GetValue<string>()?.Trim();
                    var sessionDate = SafeGetDateTime(worksheet.Cell(row, 10));
                    var startTime = SafeGetTimeSpan(worksheet.Cell(row, 11));
                    var basePrice = SafeGetDecimal(worksheet.Cell(row, 12));
                    var vipPrice = SafeGetDecimal(worksheet.Cell(row, 13));
                    var avgRating = SafeGetNullableDecimal(worksheet.Cell(row, 14));

                    // Парсим "Режиссёр / В ролях"
                    string director = null, castList = null;
                    if (!string.IsNullOrWhiteSpace(directorAndCast))
                    {
                        var slashIdx = directorAndCast.IndexOf('/');
                        if (slashIdx >= 0)
                        {
                            director = directorAndCast.Substring(0, slashIdx).Trim();
                            castList = directorAndCast.Substring(slashIdx + 1).Trim();
                        }
                        else
                        {
                            director = directorAndCast;
                        }
                    }

                    // 1. Фильм: создаём или обновляем
                    if (!movieCache.TryGetValue(title, out int movieId))
                    {
                        movieId = await connection.QueryFirstAsync<int>(@"
                            INSERT INTO dbo.Movies (title, duration_min, age_rating, director, cast_list, description, poster_url, avg_rating)
                            VALUES (@Title, @Duration, @AgeRating, @Director, @CastList, @Description, @PosterUrl, @AvgRating);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);",
                            new
                            {
                                Title = title,
                                Duration = duration,
                                AgeRating = ageRating,
                                Director = director,
                                CastList = castList,
                                Description = description,
                                PosterUrl = posterUrl,
                                AvgRating = avgRating
                            }, transaction);

                        movieCache[title] = movieId;
                        moviesCreated++;
                    }
                    else
                    {
                        // Обновляем недостающие/изменившиеся поля фильма
                        await connection.ExecuteAsync(@"
                            UPDATE dbo.Movies 
                            SET duration_min = @Duration,
                                age_rating = @AgeRating,
                                director = @Director,
                                cast_list = @CastList,
                                description = @Description,
                                poster_url = @PosterUrl,
                                avg_rating = @AvgRating
                            WHERE id = @Id",
                            new
                            {
                                Id = movieId,
                                Duration = duration,
                                AgeRating = ageRating,
                                Director = director,
                                CastList = castList,
                                Description = description,
                                PosterUrl = posterUrl,
                                AvgRating = avgRating
                            }, transaction);

                        moviesUpdated++;
                    }

                    // 2. Жанры фильма
                    if (!string.IsNullOrWhiteSpace(genresRaw))
                    {
                        var genreNames = genresRaw
                            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Distinct(StringComparer.OrdinalIgnoreCase);

                        foreach (var genreName in genreNames)
                        {
                            if (!genreCache.TryGetValue(genreName, out int genreId))
                            {
                                var existing = await connection.QueryFirstOrDefaultAsync<int?>(
                                    "SELECT id FROM dbo.Genres WHERE LOWER(name) = LOWER(@Name)",
                                    new { Name = genreName }, transaction);

                                if (existing.HasValue)
                                {
                                    genreId = existing.Value;
                                }
                                else
                                {
                                    genreId = await connection.QueryFirstAsync<int>(@"
                                        INSERT INTO dbo.Genres (name) VALUES (@Name);
                                        SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                        new { Name = genreName }, transaction);
                                }
                                genreCache[genreName] = genreId;
                            }

                            await connection.ExecuteAsync(@"
                                IF NOT EXISTS (SELECT 1 FROM dbo.MovieGenres WHERE movie_id = @MovieId AND genre_id = @GenreId)
                                    INSERT INTO dbo.MovieGenres (movie_id, genre_id) VALUES (@MovieId, @GenreId)",
                                new { MovieId = movieId, GenreId = genreId }, transaction);
                        }
                    }

                    // 3. Сеанс
                    if (sessionDate == null || string.IsNullOrWhiteSpace(hallRaw))
                    {
                        sessionsSkipped++;
                        continue;
                    }

                    // Ищем зал: точное имя или префикс до " - "
                    int hallId = 0;
                    var cleanHallName = hallRaw.Split('-')[0].Trim();

                    if (hallCache.TryGetValue(cleanHallName, out int foundHall))
                        hallId = foundHall;
                    else if (hallCache.TryGetValue(hallRaw, out foundHall))
                        hallId = foundHall;
                    else
                    {
                        var dbHall = await connection.QueryFirstOrDefaultAsync<(string Name, int Id)?>(
                            "SELECT TOP 1 name AS Name, id AS Id FROM dbo.Halls WHERE @Raw LIKE name + '%' OR name LIKE @Clean + '%'",
                            new { Raw = hallRaw, Clean = cleanHallName }, transaction);

                        if (dbHall.HasValue)
                        {
                            hallId = dbHall.Value.Id;
                            hallCache[dbHall.Value.Name] = hallId;
                        }
                    }

                    if (hallId == 0)
                    {
                        Console.WriteLine($"[Sessions] Строка {row}: зал '{hallRaw}' не найден в БД. Пропуск.");
                        sessionsSkipped++;
                        continue;
                    }

                    var sessionTime = startTime ?? TimeSpan.Zero;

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
                            StartTime = sessionTime
                        }, transaction);

                    if (existingSessionId.HasValue)
                    {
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
                            StartTime = sessionTime,
                            BasePrice = basePrice,
                            VipPrice = vipPrice
                        }, transaction);

                    sessionsInserted++;
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Movies/Sessions] Фильмов создано: {moviesCreated}, обновлено: {moviesUpdated}, сеансов добавлено: {sessionsInserted}, пропущено: {sessionsSkipped}.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ================== ПОЛЬЗОВАТЕЛИ И БИЛЕТЫ (без изменений логики) ==================
        private static async Task ImportUsers(string filePath)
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
                var existingLogins = (await connection.QueryAsync<string>(
                    "SELECT login FROM dbo.Users", transaction: transaction))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int inserted = 0, skipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var login = worksheet.Cell(row, 1).GetValue<string>();
                    if (string.IsNullOrWhiteSpace(login)) continue;
                    if (existingLogins.Contains(login)) { skipped++; continue; }

                    var email = worksheet.Cell(row, 2).GetValue<string>();
                    var passwordHash = worksheet.Cell(row, 3).GetValue<string>();
                    var fullName = worksheet.Cell(row, 4).GetValue<string>();
                    var phone = worksheet.Cell(row, 5).GetValue<string>();
                    var roleName = worksheet.Cell(row, 6).GetValue<string>();
                    var regDate = SafeGetDateTime(worksheet.Cell(row, 7)) ?? DateTime.Now;
                    var cardLevel = worksheet.Cell(row, 8).GetValue<string>();

                    var roleId = GetRoleId(roleName);
                    var bonusLevelId = GetCardLevelId(cardLevel);

                    await connection.ExecuteAsync(@"
                        INSERT INTO dbo.Users (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_level_id)
                        VALUES (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusLevelId)",
                        new
                        {
                            Login = login,
                            Email = email,
                            PasswordHash = passwordHash,
                            FullName = fullName,
                            Phone = phone,
                            RoleId = roleId,
                            RegDate = regDate,
                            BonusLevelId = bonusLevelId
                        }, transaction);

                    existingLogins.Add(login);
                    inserted++;
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Users] Вставлено: {inserted}, пропущено: {skipped}.");
            }
            catch { await transaction.RollbackAsync(); throw; }
        }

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
                var userCache = (await connection.QueryAsync<(string Login, int Id)>(
                        "SELECT login, id FROM dbo.Users", transaction: transaction))
                    .ToDictionary(x => x.Login, x => x.Id, StringComparer.OrdinalIgnoreCase);

                var sessionCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var sessionRows = await connection.QueryAsync<SessionRow>(@"
                    SELECT s.id AS Id, m.title AS Title, h.name AS Hall, 
                           s.session_date AS SessionDate, s.start_time AS StartTime
                    FROM dbo.Sessions s
                    JOIN dbo.Movies m ON s.movie_id = m.id
                    JOIN dbo.Halls h ON s.hall_id = h.id", transaction: transaction);

                foreach (var s in sessionRows)
                    sessionCache[BuildSessionKey(s.Title, s.Hall, s.SessionDate.Date, s.StartTime)] = s.Id;

                int ticketsInserted = 0, ticketsSkipped = 0, rowsSkipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var orderIdStr = worksheet.Cell(row, 1).GetValue<string>();
                    var userLogin = worksheet.Cell(row, 2).GetValue<string>();
                    var film = worksheet.Cell(row, 4).GetValue<string>();
                    var hall = worksheet.Cell(row, 5).GetValue<string>();
                    var dateTime = SafeGetDateTime(worksheet.Cell(row, 6));
                    var seatsRaw = worksheet.Cell(row, 7).GetValue<string>();
                    var count = SafeGetInt(worksheet.Cell(row, 8));
                    var total = SafeGetDecimal(worksheet.Cell(row, 9));

                    if (dateTime == null || count <= 0) { rowsSkipped++; continue; }
                    if (string.IsNullOrWhiteSpace(userLogin) || !userCache.TryGetValue(userLogin, out int userId)) { rowsSkipped++; continue; }

                    var key = BuildSessionKey(film, hall, dateTime.Value.Date, dateTime.Value.TimeOfDay);
                    if (!sessionCache.TryGetValue(key, out int sessionId)) { rowsSkipped++; continue; }

                    var seats = ParseSeats(seatsRaw, count);
                    var price = Math.Round(total / count, 2);

                    foreach (var seat in seats)
                    {
                        var exists = await connection.ExecuteScalarAsync<int>(@"
                            SELECT COUNT(1) FROM dbo.Tickets 
                            WHERE order_id = @OrderId AND session_id = @SessionId 
                              AND row_number = @Row AND seat_number = @Seat",
                            new { OrderId = orderIdStr, SessionId = sessionId, Row = seat.Row, Seat = seat.Seat }, transaction);

                        if (exists > 0) { ticketsSkipped++; continue; }

                        await connection.ExecuteAsync(@"
                            INSERT INTO dbo.Tickets (order_id, user_id, session_id, row_number, seat_number, price)
                            VALUES (@OrderId, @UserId, @SessionId, @Row, @Seat, @Price)",
                            new { OrderId = orderIdStr, UserId = userId, SessionId = sessionId, Row = seat.Row, Seat = seat.Seat, Price = price }, transaction);
                        ticketsInserted++;
                    }
                }

                await transaction.CommitAsync();
                Console.WriteLine($"[Tickets] Вставлено: {ticketsInserted}, пропущено дубликатов: {ticketsSkipped}, строк пропущено: {rowsSkipped}.");
            }
            catch { await transaction.RollbackAsync(); throw; }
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
            => $"{(film ?? "").Trim()}|{(hall ?? "").Trim()}|{date:yyyy-MM-dd}|{time:hh\\:mm\\:ss}";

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

        private static TimeSpan? SafeGetTimeSpan(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return null;
            try
            {
                if (cell.DataType == XLDataType.TimeSpan) return cell.GetTimeSpan();
                if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime().TimeOfDay;
                if (cell.DataType == XLDataType.Number) return TimeSpan.FromDays(cell.GetDouble());
                if (cell.DataType == XLDataType.Text)
                {
                    var text = cell.GetString()?.Trim();
                    if (TimeSpan.TryParse(text, out var ts)) return ts;
                    if (DateTime.TryParse(text, out var dt)) return dt.TimeOfDay;
                }
            }
            catch { }
            return null;
        }

        private static int SafeGetInt(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return 0;
            try
            {
                if (cell.DataType == XLDataType.Number) return (int)cell.GetDouble();
                if (int.TryParse(cell.GetString()?.Trim(), out var i)) return i;
            }
            catch { }
            return 0;
        }

        private static decimal SafeGetDecimal(IXLCell cell)
            => SafeGetNullableDecimal(cell) ?? 0m;

        private static decimal? SafeGetNullableDecimal(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return null;
            try
            {
                if (cell.DataType == XLDataType.Number) return (decimal)cell.GetDouble();
                var s = cell.GetString()?.Trim().Replace(',', '.');
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)) return d;
            }
            catch { }
            return null;
        }

        private static int GetRoleId(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return 1;
            var name = roleName.Trim().ToLowerInvariant();
            if (name.Contains("админ") || name.Contains("admin")) return 2;
            if (name.Contains("касс") || name.Contains("менеджер") || name.Contains("cashier")) return 3;
            return 1;
        }

        private static int GetCardLevelId(string cardName)
        {
            if (string.IsNullOrEmpty(cardName)) return 1;
            if (cardName.Contains("Базовый", StringComparison.OrdinalIgnoreCase)) return 1;
            if (cardName.Contains("Серебряный", StringComparison.OrdinalIgnoreCase)) return 2;
            if (cardName.Contains("Золотой", StringComparison.OrdinalIgnoreCase)) return 3;
            return 1;
        }

        private static List<(int Row, int Seat)> ParseSeats(string cellValue, int count)
        {
            var result = new List<(int, int)>();
            if (count <= 0) return result;
            if (string.IsNullOrWhiteSpace(cellValue))
            {
                for (int i = 0; i < count; i++) result.Add((1, 1 + i));
                return result;
            }
            var bracketIndex = cellValue.IndexOf('(');
            string rangePart = (bracketIndex >= 0 ? cellValue.Substring(0, bracketIndex) : cellValue).Trim();
            var parts = rangePart.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 2 && int.TryParse(parts[0], out int startRow) && int.TryParse(parts[1], out int startSeat))
            {
                for (int i = 0; i < count; i++) result.Add((startRow, startSeat + i));
                return result;
            }
            if (parts.Length == 1 && int.TryParse(parts[0], out int row))
            {
                for (int i = 0; i < count; i++) result.Add((row, row + i));
                return result;
            }
            for (int i = 0; i < count; i++) result.Add((1, 1 + i));
            return result;
        }
    }
}