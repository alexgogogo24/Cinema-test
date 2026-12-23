using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cinema
{
    public static class FullDatabaseImporter
    {
        public static async Task ImportAllAsync(string folderPath = null)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            Debug.WriteLine("=== Запуск полного импорта БД ===");

            // 0. Базовые справочники
            await SeedBaseDictionariesAsync(connection);

            // 1. Пользователи + любимые жанры
            var usersPath = FindFile("Cinema_Users_import.xlsx", folderPath);
            if (usersPath != null)
                await ImportUsersAsync(connection, usersPath);

            // 2. Фильмы + жанры + залы + сеансы
            var moviesPath = FindFile("Cinema_Movies_Sessions_import.xlsx", folderPath);
            if (moviesPath != null)
                await ImportMoviesAndSessionsAsync(connection, moviesPath);

            // 3. Заказы + билеты
            var ticketsPath = FindFile("Cinema_Tickets_import.xlsx", folderPath);
            if (ticketsPath != null)
                await ImportOrdersAndTicketsAsync(connection, ticketsPath);

            // 4. Отзывы
            var reviewsPath = FindFile("Cinema_Reviews_import.xlsx", folderPath);
            if (reviewsPath != null)
                await ImportReviewsAsync(connection, reviewsPath);

            Debug.WriteLine("=== Полный импорт БД завершён ===");
        }

        // =====================================================================
        // 0. СПРАВОЧНИКИ
        // =====================================================================
        private static async Task SeedBaseDictionariesAsync(SqlConnection conn)
        {
            // Roles: 1 - клиент, 2 - администратор, 3 - кассир
            await EnsureDictionaryValueAsync(conn, "Roles", 1, "клиент");
            await EnsureDictionaryValueAsync(conn, "Roles", 2, "администратор");
            await EnsureDictionaryValueAsync(conn, "Roles", 3, "кассир");

            // BonusLevels: 1 - Базовый, 2 - Серебряный, 3 - Золотой
            await EnsureDictionaryValueAsync(conn, "BonusLevels", 1, "Базовый");
            await EnsureDictionaryValueAsync(conn, "BonusLevels", 2, "Серебряный");
            await EnsureDictionaryValueAsync(conn, "BonusLevels", 3, "Золотой");

            // Стандартные статусы заказов
            await EnsureLookupByNameAsync(conn, "OrderStatuses", "Оплачен");
            await EnsureLookupByNameAsync(conn, "OrderStatuses", "Забронирован");
            await EnsureLookupByNameAsync(conn, "OrderStatuses", "Возврат");
            await EnsureLookupByNameAsync(conn, "OrderStatuses", "Отменён");

            // Стандартные способы оплаты
            await EnsureLookupByNameAsync(conn, "PaymentMethods", "Банковская карта (онлайн)");
            await EnsureLookupByNameAsync(conn, "PaymentMethods", "СБП (онлайн)");
            await EnsureLookupByNameAsync(conn, "PaymentMethods", "Наличные (касса)");
            await EnsureLookupByNameAsync(conn, "PaymentMethods", "Банковская карта (касса)");

            // Стандартные типы залов
            await EnsureLookupByNameAsync(conn, "HallTypes", "IMAX 3D");
            await EnsureLookupByNameAsync(conn, "HallTypes", "Dolby Atmos");
            await EnsureLookupByNameAsync(conn, "HallTypes", "Стандарт 2D");
            await EnsureLookupByNameAsync(conn, "HallTypes", "VIP-зал");
        }

        private static async Task EnsureDictionaryValueAsync(SqlConnection conn, string table, int id, string name)
        {
            try
            {
                var existsId = await conn.ExecuteScalarAsync<int?>(
                    $"SELECT TOP 1 id FROM dbo.[{table}] WHERE id = @Id", new { Id = id });
                if (existsId.HasValue) return;

                var isIdentity = await IsIdentityColumnAsync(conn, table, "id");
                if (isIdentity) await conn.ExecuteAsync($"SET IDENTITY_INSERT dbo.[{table}] ON");

                try
                {
                    await conn.ExecuteAsync(
                        $"INSERT INTO dbo.[{table}] (id, name) VALUES (@Id, @Name)",
                        new { Id = id, Name = name });
                }
                finally
                {
                    if (isIdentity) await conn.ExecuteAsync($"SET IDENTITY_INSERT dbo.[{table}] OFF");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Seed] {table} ({id}, {name}): {ex.Message}");
            }
        }

        private static async Task<int> EnsureLookupByNameAsync(SqlConnection conn, string table, string name)
        {
            var existing = await conn.QueryFirstOrDefaultAsync<int?>(
                $"SELECT TOP 1 id FROM dbo.[{table}] WHERE LOWER(name) = LOWER(@Name)",
                new { Name = name });

            if (existing.HasValue) return existing.Value;

            try
            {
                return await conn.QueryFirstAsync<int>($@"
                    INSERT INTO dbo.[{table}] (name) VALUES (@Name);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new { Name = name });
            }
            catch
            {
                var fallback = await conn.QueryFirstOrDefaultAsync<int?>(
                    $"SELECT TOP 1 id FROM dbo.[{table}] ORDER BY id");
                return fallback ?? 1;
            }
        }

        private static async Task<int> EnsureGenreAsync(SqlConnection conn, string genreName)
        {
            var clean = genreName.Trim();
            var existing = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 id FROM dbo.Genres WHERE LOWER(name) = LOWER(@Name)",
                new { Name = clean });
            if (existing.HasValue) return existing.Value;

            return await conn.QueryFirstAsync<int>(@"
                INSERT INTO dbo.Genres (name) VALUES (@Name);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { Name = clean });
        }

        private static async Task<bool> IsIdentityColumnAsync(SqlConnection conn, string table, string column)
        {
            try
            {
                var res = await conn.ExecuteScalarAsync<int?>($@"
                    SELECT CAST(COLUMNPROPERTY(OBJECT_ID('dbo.[{table}]'), '{column}', 'IsIdentity') AS INT)");
                return res == 1;
            }
            catch { return false; }
        }

        // =====================================================================
        // 1. ПОЛЬЗОВАТЕЛИ + ЛЮБИМЫЕ ЖАНРЫ
        // =====================================================================
        private static async Task ImportUsersAsync(SqlConnection conn, string filePath)
        {
            using var stream = OpenReadShare(filePath);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return;

            int added = 0, skipped = 0;

            for (int row = 2; row <= lastRow; row++)
            {
                var login = ws.Cell(row, 1).GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(login)) continue;

                var exists = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM dbo.Users WHERE login = @Login",
                    new { Login = login });
                if (exists > 0) { skipped++; continue; }

                var email = ws.Cell(row, 2).GetString()?.Trim() ?? "";
                var hash = ws.Cell(row, 3).GetString()?.Trim() ?? "";
                var fullName = ws.Cell(row, 4).GetString()?.Trim() ?? "";
                var phone = ws.Cell(row, 5).GetString()?.Trim();
                var roleRaw = ws.Cell(row, 6).GetString()?.Trim() ?? "";
                var regDate = SafeGetDateTime(ws.Cell(row, 7)) ?? DateTime.Now;
                var bonusCard = ws.Cell(row, 8).GetString()?.Trim();
                var favoriteGenresRaw = ws.Cell(row, 9).GetString()?.Trim();

                int roleId = MapRoleId(roleRaw);
                int bonusLevelId = MapBonusLevelId(bonusCard);

                int userId = await conn.QueryFirstAsync<int>(@"
                    INSERT INTO dbo.Users (login, email, password_hash, full_name, phone, role_id, registration_date, bonus_card, bonus_level_id)
                    VALUES (@Login, @Email, @PasswordHash, @FullName, @Phone, @RoleId, @RegDate, @BonusCard, @BonusLevelId);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new
                    {
                        Login = login,
                        Email = email,
                        PasswordHash = hash,
                        FullName = fullName,
                        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
                        RoleId = roleId,
                        RegDate = regDate,
                        BonusCard = string.IsNullOrWhiteSpace(bonusCard) ? null : bonusCard,
                        BonusLevelId = bonusLevelId
                    });

                // Любимые жанры
                if (!string.IsNullOrWhiteSpace(favoriteGenresRaw))
                {
                    var genres = favoriteGenresRaw
                        .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Distinct(StringComparer.OrdinalIgnoreCase);

                    foreach (var g in genres)
                    {
                        int genreId = await EnsureGenreAsync(conn, g);
                        await conn.ExecuteAsync(@"
                            IF NOT EXISTS (SELECT 1 FROM dbo.UserFavoriteGenres WHERE user_id = @UserId AND genre_id = @GenreId)
                                INSERT INTO dbo.UserFavoriteGenres (user_id, genre_id) VALUES (@UserId, @GenreId)",
                            new { UserId = userId, GenreId = genreId });
                    }
                }

                added++;
            }

            Debug.WriteLine($"[Users] Добавлено: {added}, пропущено: {skipped}");
        }

        // =====================================================================
        // 2. ФИЛЬМЫ + ЖАНРЫ + ЗАЛЫ + СЕАНСЫ
        // =====================================================================
        private static async Task ImportMoviesAndSessionsAsync(SqlConnection conn, string filePath)
        {
            await EnsureReleaseYearColumnAsync(conn);

            using var stream = OpenReadShare(filePath);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return;

            var movieCache = (await conn.QueryAsync<(string Title, int Id)>("SELECT title, id FROM dbo.Movies"))
                .ToDictionary(x => x.Title.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            int moviesAdded = 0, sessionsAdded = 0;

            for (int row = 2; row <= lastRow; row++)
            {
                var title = ws.Cell(row, 1).GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(title)) continue;

                var genresRaw = ws.Cell(row, 2).GetString()?.Trim();
                var duration = SafeGetInt(ws.Cell(row, 3), 100);
                var ageRating = ws.Cell(row, 4).GetString()?.Trim();
                var directorAndCast = ws.Cell(row, 5).GetString()?.Trim();
                var description = ws.Cell(row, 6).GetString()?.Trim();
                var posterUrl = ws.Cell(row, 7).GetString()?.Trim();
                var hallRaw = ws.Cell(row, 8).GetString()?.Trim();
                var hallSchemaRaw = ws.Cell(row, 9).GetString()?.Trim();
                var sessionDate = SafeGetDateTime(ws.Cell(row, 10));
                var startTime = SafeGetTimeSpan(ws.Cell(row, 11));
                var basePrice = SafeGetDecimal(ws.Cell(row, 12));
                var vipPrice = SafeGetDecimal(ws.Cell(row, 13));
                var avgRating = SafeGetNullableDecimal(ws.Cell(row, 14));

                // Директор / В ролях
                string director = null, castList = null;
                if (!string.IsNullOrWhiteSpace(directorAndCast))
                {
                    var slash = directorAndCast.IndexOf('/');
                    if (slash >= 0)
                    {
                        director = directorAndCast.Substring(0, slash).Trim();
                        castList = directorAndCast.Substring(slash + 1).Trim();
                    }
                    else director = directorAndCast;
                }

                int? releaseYear = sessionDate?.Year;

                // Фильм
                if (!movieCache.TryGetValue(title, out int movieId))
                {
                    movieId = await conn.QueryFirstAsync<int>(@"
                        INSERT INTO dbo.Movies (title, duration_min, age_rating, director, cast_list, description, poster_url, avg_rating, release_year)
                        VALUES (@Title, @Duration, @AgeRating, @Director, @CastList, @Description, @PosterUrl, @AvgRating, @ReleaseYear);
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
                            AvgRating = avgRating,
                            ReleaseYear = releaseYear
                        });

                    movieCache[title] = movieId;
                    moviesAdded++;
                }
                else
                {
                    await conn.ExecuteAsync(@"
                        UPDATE dbo.Movies
                        SET duration_min = @Duration,
                            age_rating = @AgeRating,
                            director = @Director,
                            cast_list = @CastList,
                            description = @Description,
                            poster_url = @PosterUrl,
                            avg_rating = @AvgRating,
                            release_year = ISNULL(release_year, @ReleaseYear)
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
                            AvgRating = avgRating,
                            ReleaseYear = releaseYear
                        });
                }

                // Жанры фильма (убираем дубли вроде "драма; драма")
                if (!string.IsNullOrWhiteSpace(genresRaw))
                {
                    var genreNames = genresRaw
                        .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Distinct(StringComparer.OrdinalIgnoreCase);

                    foreach (var g in genreNames)
                    {
                        int genreId = await EnsureGenreAsync(conn, g);
                        await conn.ExecuteAsync(@"
                            IF NOT EXISTS (SELECT 1 FROM dbo.MovieGenres WHERE movie_id = @MovieId AND genre_id = @GenreId)
                                INSERT INTO dbo.MovieGenres (movie_id, genre_id) VALUES (@MovieId, @GenreId)",
                            new { MovieId = movieId, GenreId = genreId });
                    }
                }

                // Зал и сеанс
                if (sessionDate == null || string.IsNullOrWhiteSpace(hallRaw)) continue;

                int hallId = await EnsureHallAsync(conn, hallRaw, hallSchemaRaw);
                if (hallId == 0) continue;

                var time = startTime ?? TimeSpan.Zero;

                var existingSession = await conn.QueryFirstOrDefaultAsync<int?>(@"
                    SELECT id FROM dbo.Sessions
                    WHERE movie_id = @MovieId AND hall_id = @HallId
                      AND CAST(session_date AS date) = @Date AND start_time = @Time",
                    new { MovieId = movieId, HallId = hallId, Date = sessionDate.Value.Date, Time = time });

                if (existingSession.HasValue) continue;

                await conn.ExecuteAsync(@"
                    INSERT INTO dbo.Sessions (movie_id, hall_id, session_date, start_time, base_price, vip_price)
                    VALUES (@MovieId, @HallId, @SessionDate, @StartTime, @BasePrice, @VipPrice)",
                    new
                    {
                        MovieId = movieId,
                        HallId = hallId,
                        SessionDate = sessionDate.Value.Date,
                        StartTime = time,
                        BasePrice = basePrice,
                        VipPrice = vipPrice
                    });

                sessionsAdded++;
            }

            Debug.WriteLine($"[Movies/Sessions] Фильмов добавлено: {moviesAdded}, сеансов: {sessionsAdded}");
        }

        private static async Task<int> EnsureHallAsync(SqlConnection conn, string hallRaw, string schemaRaw)
        {
            // Пример: "Зал №1 IMAX - IMAX 3D - 120"
            var parts = Regex.Split(hallRaw, @"\s+-\s+");
            string hallName = parts.Length >= 1 ? parts[0].Trim() : hallRaw.Trim();
            string hallTypeName = parts.Length >= 2 ? parts[1].Trim() : "Стандарт 2D";
            int capacity = 50;

            if (parts.Length >= 3)
            {
                var digits = Regex.Match(parts[2], @"\d+");
                if (digits.Success && int.TryParse(digits.Value, out int cap)) capacity = cap;
            }

            int rowsCount = 0, seatsPerRow = 0, vipRows = 0;
            if (!string.IsNullOrWhiteSpace(schemaRaw))
            {
                var mRows = Regex.Match(schemaRaw, @"(\d+)\s*ряд", RegexOptions.IgnoreCase);
                if (mRows.Success) int.TryParse(mRows.Groups[1].Value, out rowsCount);

                var mSeats = Regex.Match(schemaRaw, @"x\s*(\d+)\s*мест", RegexOptions.IgnoreCase);
                if (mSeats.Success) int.TryParse(mSeats.Groups[1].Value, out seatsPerRow);

                var vipPart = schemaRaw.Split(new[] { "VIP:", "VIP :" }, StringSplitOptions.None).LastOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(vipPart))
                {
                    if (vipPart.IndexOf("нет", StringComparison.OrdinalIgnoreCase) >= 0) vipRows = 0;
                    else if (vipPart.IndexOf("все", StringComparison.OrdinalIgnoreCase) >= 0) vipRows = rowsCount;
                    else
                    {
                        var mRange = Regex.Match(vipPart, @"(\d+)\s*-\s*(\d+)");
                        if (mRange.Success &&
                            int.TryParse(mRange.Groups[1].Value, out int a) &&
                            int.TryParse(mRange.Groups[2].Value, out int b))
                            vipRows = Math.Abs(b - a) + 1;
                        else if (Regex.IsMatch(vipPart, @"\d+")) vipRows = 1;
                    }
                }
            }

            var existingId = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT TOP 1 id FROM dbo.Halls WHERE LOWER(name) = LOWER(@Name)",
                new { Name = hallName });
            if (existingId.HasValue) return existingId.Value;

            int hallTypeId = await EnsureLookupByNameAsync(conn, "HallTypes", hallTypeName);

            return await conn.QueryFirstAsync<int>(@"
                INSERT INTO dbo.Halls (name, hall_type_id, capacity, rows_count, seats_per_row, vip_rows)
                VALUES (@Name, @HallTypeId, @Capacity, @RowsCount, @SeatsPerRow, @VipRows);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new
                {
                    Name = hallName,
                    HallTypeId = hallTypeId,
                    Capacity = capacity,
                    RowsCount = rowsCount,
                    SeatsPerRow = seatsPerRow,
                    VipRows = vipRows
                });
        }

        // =====================================================================
        // 3. ЗАКАЗЫ + БИЛЕТЫ
        // =====================================================================
        private static async Task ImportOrdersAndTicketsAsync(SqlConnection conn, string filePath)
        {
            using var stream = OpenReadShare(filePath);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return;

            var userCache = (await conn.QueryAsync<(string Login, int Id)>("SELECT login, id FROM dbo.Users"))
                .ToDictionary(x => x.Login.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            var movieCache = (await conn.QueryAsync<(string Title, int Id)>("SELECT title, id FROM dbo.Movies"))
                .ToDictionary(x => x.Title.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            var sessionCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var sessionRows = await conn.QueryAsync<SessionRow>(@"
                SELECT s.id AS Id, m.title AS Title, h.name AS Hall,
                       s.session_date AS SessionDate, s.start_time AS StartTime
                FROM dbo.Sessions s
                JOIN dbo.Movies m ON m.id = s.movie_id
                JOIN dbo.Halls h ON h.id = s.hall_id");

            foreach (var s in sessionRows)
                sessionCache[SessionKey(s.Title, s.Hall, s.SessionDate.Date, s.StartTime)] = s.Id;

            int ordersAdded = 0, ticketsAdded = 0;

            for (int row = 2; row <= lastRow; row++)
            {
                var orderNumber = ws.Cell(row, 1).GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(orderNumber)) continue;

                var buyerRaw = ws.Cell(row, 2).GetString()?.Trim();
                var buyerLogin = ExtractLogin(buyerRaw);
                var buyerEmail = ws.Cell(row, 3).GetString()?.Trim();
                var filmTitle = ws.Cell(row, 4).GetString()?.Trim();
                var hallRaw = ws.Cell(row, 5).GetString()?.Trim();
                var sessionDateTime = SafeGetDateTime(ws.Cell(row, 6));
                var seatsRaw = ws.Cell(row, 7).GetString()?.Trim();
                var ticketCount = SafeGetInt(ws.Cell(row, 8), 1);
                var totalAmount = SafeGetDecimal(ws.Cell(row, 9));
                var paymentRaw = ws.Cell(row, 10).GetString()?.Trim();
                var statusRaw = ws.Cell(row, 11).GetString()?.Trim();
                var processedRaw = ws.Cell(row, 12).GetString()?.Trim();
                var purchaseDate = SafeGetDateTime(ws.Cell(row, 13)) ?? DateTime.Now;

                if (ticketCount <= 0) ticketCount = 1;

                int? userId = null;
                if (!string.IsNullOrWhiteSpace(buyerLogin) && userCache.TryGetValue(buyerLogin, out int uid))
                    userId = uid;

                int? sessionId = null;
                if (sessionDateTime.HasValue && !string.IsNullOrWhiteSpace(filmTitle) && !string.IsNullOrWhiteSpace(hallRaw))
                {
                    var key = SessionKey(filmTitle, hallRaw, sessionDateTime.Value.Date, sessionDateTime.Value.TimeOfDay);
                    if (sessionCache.TryGetValue(key, out int sid))
                        sessionId = sid;
                    else
                    {
                        // Ищем по префиксу названия зала
                        var match = sessionCache.FirstOrDefault(kv =>
                            kv.Key.StartsWith(filmTitle, StringComparison.OrdinalIgnoreCase) &&
                            kv.Key.Contains(hallRaw, StringComparison.OrdinalIgnoreCase) &&
                            kv.Key.Contains(sessionDateTime.Value.ToString("yyyy-MM-dd")));
                        if (match.Value > 0) sessionId = match.Value;
                    }
                }

                int paymentMethodId = await EnsureLookupByNameAsync(conn, "PaymentMethods", paymentRaw ?? "Банковская карта (онлайн)");
                int statusId = await EnsureLookupByNameAsync(conn, "OrderStatuses", statusRaw ?? "Оплачен");

                int? processedByUserId = null;
                if (!string.IsNullOrWhiteSpace(processedRaw) &&
                    !processedRaw.StartsWith("Онлайн", StringComparison.OrdinalIgnoreCase))
                {
                    var cashierLogin = ExtractLogin(processedRaw);
                    if (!string.IsNullOrWhiteSpace(cashierLogin) &&
                        userCache.TryGetValue(cashierLogin, out int cashierId))
                        processedByUserId = cashierId;
                }

                // Проверяем, нет ли уже такого заказа
                var existingOrderId = await conn.QueryFirstOrDefaultAsync<int?>(
                    "SELECT TOP 1 id FROM dbo.Orders WHERE order_number = @Num",
                    new { Num = orderNumber });

                int orderId;
                if (existingOrderId.HasValue)
                {
                    orderId = existingOrderId.Value;
                }
                else
                {
                    orderId = await conn.QueryFirstAsync<int>(@"
                        INSERT INTO dbo.Orders 
                            (order_number, user_id, buyer_email, session_id, payment_method_id, status_id, 
                             processed_by_user_id, purchase_datetime, ticket_count, total_amount)
                        VALUES 
                            (@OrderNumber, @UserId, @BuyerEmail, @SessionId, @PaymentMethodId, @StatusId,
                             @ProcessedByUserId, @PurchaseDatetime, @TicketCount, @TotalAmount);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        new
                        {
                            OrderNumber = orderNumber,
                            UserId = userId,
                            BuyerEmail = buyerEmail,
                            SessionId = sessionId,
                            PaymentMethodId = paymentMethodId,
                            StatusId = statusId,
                            ProcessedByUserId = processedByUserId,
                            PurchaseDatetime = purchaseDate,
                            TicketCount = ticketCount,
                            TotalAmount = totalAmount
                        });

                    ordersAdded++;
                }

                // Билеты из строки мест
                var seats = ParseSeatsWithTypes(seatsRaw, ticketCount);
                var price = Math.Round(totalAmount / ticketCount, 2);

                foreach (var seat in seats)
                {
                    var exists = await conn.ExecuteScalarAsync<int>(@"
                        SELECT COUNT(1) FROM dbo.Tickets
                        WHERE order_id = @OrderId AND row_number = @Row AND seat_number = @Seat",
                        new { OrderId = orderId, Row = seat.Row, Seat = seat.Seat });

                    if (exists > 0) continue;

                    await conn.ExecuteAsync(@"
                        INSERT INTO dbo.Tickets (order_id, row_number, seat_number, seat_type, price)
                        VALUES (@OrderId, @RowNumber, @SeatNumber, @SeatType, @Price)",
                        new
                        {
                            OrderId = orderId,
                            RowNumber = seat.Row,
                            SeatNumber = seat.Seat,
                            SeatType = string.IsNullOrWhiteSpace(seat.Type) ? "Стандарт" : seat.Type,
                            Price = price
                        });

                    ticketsAdded++;
                }
            }

            Debug.WriteLine($"[Orders/Tickets] Заказов: {ordersAdded}, билетов: {ticketsAdded}");
        }

        // =====================================================================
        // 4. ОТЗЫВЫ
        // =====================================================================
        private static async Task ImportReviewsAsync(SqlConnection conn, string filePath)
        {
            using var stream = OpenReadShare(filePath);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) return;

            var userCache = (await conn.QueryAsync<(string Login, int Id)>("SELECT login, id FROM dbo.Users"))
                .ToDictionary(x => x.Login.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            var movieCache = (await conn.QueryAsync<(string Title, int Id)>("SELECT title, id FROM dbo.Movies"))
                .ToDictionary(x => x.Title.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            var orderCache = (await conn.QueryAsync<(string Num, int Id)>("SELECT order_number, id FROM dbo.Orders WHERE order_number IS NOT NULL"))
                .ToDictionary(x => x.Num.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

            int added = 0, skipped = 0;

            for (int row = 2; row <= lastRow; row++)
            {
                var reviewIdRaw = ws.Cell(row, 1).GetString()?.Trim();
                var filmTitle = ws.Cell(row, 2).GetString()?.Trim();
                var authorLogin = ws.Cell(row, 5).GetString()?.Trim();
                var orderNum = ws.Cell(row, 7).GetString()?.Trim();
                var rating = SafeGetInt(ws.Cell(row, 8), 5);
                var text = ws.Cell(row, 9).GetString()?.Trim();
                var date = SafeGetDateTime(ws.Cell(row, 10)) ?? DateTime.Now;

                if (string.IsNullOrWhiteSpace(filmTitle) || string.IsNullOrWhiteSpace(authorLogin)) continue;

                int? movieId = movieCache.TryGetValue(filmTitle, out int mid) ? mid : null;
                int? userId = userCache.TryGetValue(authorLogin, out int uid) ? uid : null;
                int? orderId = null;

                if (!string.IsNullOrWhiteSpace(orderNum) && orderCache.TryGetValue(orderNum, out int oid))
                    orderId = oid;

                if (!movieId.HasValue || !userId.HasValue) { skipped++; continue; }

                // Проверка дубликата по тексту/дате/автору
                var exists = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1) FROM dbo.Reviews
                    WHERE user_id = @UserId AND movie_id = @MovieId AND review_datetime = @Date",
                    new { UserId = userId.Value, MovieId = movieId.Value, Date = date });

                if (exists > 0) { skipped++; continue; }

                await conn.ExecuteAsync(@"
                    INSERT INTO dbo.Reviews (user_id, movie_id, order_id, rating, review_text, review_datetime)
                    VALUES (@UserId, @MovieId, @OrderId, @Rating, @Text, @Date)",
                    new
                    {
                        UserId = userId.Value,
                        MovieId = movieId.Value,
                        OrderId = orderId,
                        Rating = rating,
                        Text = text,
                        Date = date
                    });

                added++;
            }

            Debug.WriteLine($"[Reviews] Добавлено: {added}, пропущено: {skipped}");
        }

        // =====================================================================
        // ВСПОМОГАТЕЛЬНОЕ
        // =====================================================================
        private class SessionRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Hall { get; set; }
            public DateTime SessionDate { get; set; }
            public TimeSpan StartTime { get; set; }
        }

        private static string SessionKey(string film, string hall, DateTime date, TimeSpan time)
            => $"{(film ?? "").Trim()}|{(hall ?? "").Trim()}|{date:yyyy-MM-dd}|{time:hh\\:mm\\:ss}";

        private static string ExtractLogin(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var idx = raw.IndexOf('(');
            return idx > 0 ? raw.Substring(0, idx).Trim() : raw.Trim();
        }

        private static List<(int Row, int Seat, string Type)> ParseSeatsWithTypes(string raw, int count)
        {
            var result = new List<(int Row, int Seat, string Type)>();
            if (count <= 0) return result;

            if (string.IsNullOrWhiteSpace(raw))
            {
                for (int i = 0; i < count; i++) result.Add((1, 1 + i, "Стандарт"));
                return result;
            }

            var segments = raw.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var regex = new Regex(@"^(\d+)\s*-\s*(\d+)\s*(?:\(([^)]+)\))?", RegexOptions.IgnoreCase);

            foreach (var seg in segments)
            {
                var m = regex.Match(seg);
                if (m.Success &&
                    int.TryParse(m.Groups[1].Value, out int r) &&
                    int.TryParse(m.Groups[2].Value, out int s))
                {
                    string type = m.Groups[3].Success ? m.Groups[3].Value.Trim() : "Стандарт";
                    result.Add((r, s, type));
                }
            }

            while (result.Count < count)
            {
                if (result.Count > 0)
                {
                    var last = result[result.Count - 1];
                    result.Add((last.Row, last.Seat + 1, last.Type));
                }
                else result.Add((1, result.Count + 1, "Стандарт"));
            }

            return result;
        }

        private static int MapRoleId(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return 1;
            var s = roleName.Trim().ToLowerInvariant();
            if (s.Contains("админ") || s.Contains("admin")) return 2;
            if (s.Contains("касс") || s.Contains("менедж") || s.Contains("cashier")) return 3;
            return 1;
        }

        private static int MapBonusLevelId(string cardText)
        {
            if (string.IsNullOrWhiteSpace(cardText)) return 1;
            var s = cardText.ToLowerInvariant();
            if (s.Contains("золот")) return 3;
            if (s.Contains("серебр")) return 2;
            return 1;
        }

        private static async Task EnsureReleaseYearColumnAsync(SqlConnection conn)
        {
            try
            {
                await conn.ExecuteAsync(@"
                    IF COL_LENGTH('dbo.Movies', 'release_year') IS NULL
                        ALTER TABLE dbo.Movies ADD release_year INT NULL;");
            }
            catch { }
        }

        private static FileStream OpenReadShare(string path)
            => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        private static string FindFile(string fileName, string explicitFolder)
        {
            if (!string.IsNullOrWhiteSpace(explicitFolder))
            {
                var direct = Path.Combine(explicitFolder, fileName);
                if (File.Exists(direct)) return direct;
            }

            foreach (var start in new[] { AppContext.BaseDirectory, AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() })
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
                    if (DateTime.TryParseExact(text, new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "dd.MM.yyyy HH:mm" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return dt;
                    if (DateTime.TryParse(text, out dt)) return dt;
                }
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

        private static int SafeGetInt(IXLCell cell, int defaultValue)
        {
            if (cell == null || cell.IsEmpty()) return defaultValue;
            try
            {
                if (cell.DataType == XLDataType.Number) return (int)cell.GetDouble();
                if (int.TryParse(cell.GetString()?.Trim(), out int v)) return v;
            }
            catch { }
            return defaultValue;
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
    }
}