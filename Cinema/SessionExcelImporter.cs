using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public static class SessionExcelImporter
    {
        private const string ExcelFileName = "Cinema_Movies_Sessions_import.xlsx";

        /// <summary>
        /// Импортирует фильмы, жанры, залы и сеансы из Cinema_Movies_Sessions_import.xlsx
        /// в таблицы dbo.Movies, dbo.Genres, dbo.MovieGenres, dbo.Halls и dbo.Sessions.
        /// </summary>
        public static async Task<(int SessionsInserted, int SessionsSkipped)> ImportAsync(string filePath = null)
        {
            string resolvedPath = string.IsNullOrWhiteSpace(filePath) ? FindExcelFile() : filePath;

            if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
                throw new FileNotFoundException($"Файл {ExcelFileName} не найден.", resolvedPath ?? ExcelFileName);

            using var workbook = new XLWorkbook(resolvedPath);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

            if (lastRow < 2)
                return (0, 0);

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await EnsureReleaseYearColumnAsync(connection);

            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Кеши справочников
                var movieCache = (await connection.QueryAsync<(string Title, int Id)>(
                        "SELECT title, id FROM dbo.Movies", transaction: transaction))
                    .ToDictionary(x => x.Title.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                var hallCache = (await connection.QueryAsync<(string Name, int Id)>(
                        "SELECT name, id FROM dbo.Halls", transaction: transaction))
                    .ToDictionary(x => x.Name.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                var genreCache = (await connection.QueryAsync<(string Name, int Id)>(
                        "SELECT name, id FROM dbo.Genres", transaction: transaction))
                    .ToDictionary(x => x.Name.Trim(), x => x.Id, StringComparer.OrdinalIgnoreCase);

                int sessionsInserted = 0;
                int sessionsSkipped = 0;

                for (int row = 2; row <= lastRow; row++)
                {
                    var title = ws.Cell(row, 1).GetString()?.Trim();
                    if (string.IsNullOrWhiteSpace(title)) continue;

                    var genresRaw = ws.Cell(row, 2).GetString()?.Trim();
                    var duration = SafeGetInt(ws.Cell(row, 3));
                    var ageRating = ws.Cell(row, 4).GetString()?.Trim();
                    var directorAndCast = ws.Cell(row, 5).GetString()?.Trim();
                    var description = ws.Cell(row, 6).GetString()?.Trim();
                    var posterUrl = ws.Cell(row, 7).GetString()?.Trim();
                    var hallRaw = ws.Cell(row, 8).GetString()?.Trim();

                    var sessionDate = SafeGetDateTime(ws.Cell(row, 10));
                    var startTime = SafeGetTimeSpan(ws.Cell(row, 11));
                    var basePrice = SafeGetDecimal(ws.Cell(row, 12));
                    var vipPrice = SafeGetDecimal(ws.Cell(row, 13));
                    var avgRating = SafeGetNullableDecimal(ws.Cell(row, 14));

                    // Разбор "Режиссёр / В ролях"
                    string director = null, castList = null;
                    if (!string.IsNullOrWhiteSpace(directorAndCast))
                    {
                        int slashIdx = directorAndCast.IndexOf('/');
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

                    int? releaseYear = sessionDate?.Year;

                    // 1. Фильм: находим или создаём/обновляем
                    if (!movieCache.TryGetValue(title, out int movieId))
                    {
                        movieId = await connection.QueryFirstAsync<int>(@"
                            INSERT INTO dbo.Movies 
                                (title, duration_min, age_rating, director, cast_list, description, poster_url, avg_rating, release_year)
                            VALUES 
                                (@Title, @Duration, @AgeRating, @Director, @CastList, @Description, @PosterUrl, @AvgRating, @ReleaseYear);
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
                            }, transaction);

                        movieCache[title] = movieId;
                    }
                    else
                    {
                        await connection.ExecuteAsync(@"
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
                            }, transaction);
                    }

                    // 2. Жанры фильма
                    if (!string.IsNullOrWhiteSpace(genresRaw))
                    {
                        var genreNames = genresRaw
                            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Distinct(StringComparer.OrdinalIgnoreCase);

                        foreach (var genreName in genreNames)
                        {
                            if (!genreCache.TryGetValue(genreName, out int genreId))
                            {
                                var existingGenre = await connection.QueryFirstOrDefaultAsync<int?>(
                                    "SELECT id FROM dbo.Genres WHERE LOWER(name) = LOWER(@Name)",
                                    new { Name = genreName }, transaction);

                                if (existingGenre.HasValue)
                                {
                                    genreId = existingGenre.Value;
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

                    // 3. Зал и сеанс
                    if (sessionDate == null || string.IsNullOrWhiteSpace(hallRaw))
                    {
                        sessionsSkipped++;
                        continue;
                    }

                    int hallId = await GetOrCreateHallIdAsync(connection, transaction, hallCache, hallRaw);
                    if (hallId == 0)
                    {
                        Debug.WriteLine($"[SessionImporter] Не удалось определить зал '{hallRaw}' (строка {row}).");
                        sessionsSkipped++;
                        continue;
                    }

                    var time = startTime ?? TimeSpan.Zero;

                    // Проверка дубликата сеанса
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
                            StartTime = time
                        }, transaction);

                    if (existingSessionId.HasValue)
                    {
                        sessionsSkipped++;
                        continue;
                    }

                    // Вставка сеанса точно по колонкам со скриншота:
                    // id, movie_id, hall_id, session_date, start_time, base_price, vip_price
                    await connection.ExecuteAsync(@"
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
                        }, transaction);

                    sessionsInserted++;
                }

                await transaction.CommitAsync();
                return (sessionsInserted, sessionsSkipped);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Ищет зал по имени в кеше/БД, а если его нет — создаёт запись в dbo.Halls.
        /// </summary>
        private static async Task<int> GetOrCreateHallIdAsync(
            SqlConnection conn,
            System.Data.IDbTransaction transaction,
            Dictionary<string, int> hallCache,
            string hallRaw)
        {
            var cleanName = hallRaw.Split('(')[0].Trim();

            // 1. Точное или сокращённое совпадение с существующими залами
            if (hallCache.TryGetValue(hallRaw, out int id) && id > 0) return id;
            if (hallCache.TryGetValue(cleanName, out id) && id > 0) return id;

            var byPrefix = hallCache.FirstOrDefault(kv =>
                hallRaw.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase) ||
                kv.Key.StartsWith(cleanName, StringComparison.OrdinalIgnoreCase));

            if (byPrefix.Value > 0) return byPrefix.Value;

            // 2. Создаём новый зал в dbo.Halls (адаптируясь под колонки таблицы)
            try
            {
                var columns = (await conn.QueryAsync<ColumnInfo>(@"
                    SELECT COLUMN_NAME AS Name, DATA_TYPE AS DataType, 
                           IS_NULLABLE AS IsNullable, COLUMN_DEFAULT AS DefaultValue
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME = 'Halls' AND TABLE_SCHEMA = 'dbo'",
                    transaction: transaction)).ToList();

                // Пытаемся вытащить вместимость из строки вида "Зал №1 (IMAX - 3D - 120)"
                int? capacity = null;
                var digitsMatch = System.Text.RegularExpressions.Regex.Match(hallRaw, @"(\d+)\s*\)?$");
                if (digitsMatch.Success && int.TryParse(digitsMatch.Groups[1].Value, out int parsedCap))
                    capacity = parsedCap;

                var colNames = new List<string>();
                var paramNames = new List<string>();
                var parameters = new DynamicParameters();

                int idx = 0;
                foreach (var col in columns)
                {
                    if (col.Name.Equals("id", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var colLower = col.Name.ToLowerInvariant();
                    bool hasDefault = !string.IsNullOrEmpty(col.DefaultValue);
                    bool isNullable = col.IsNullable == "YES";

                    string valParam = null;
                    object val = null;

                    if (colLower.Contains("name") || colLower.Contains("title"))
                    {
                        valParam = $"@p{idx++}";
                        val = cleanName;
                    }
                    else if (isNullable && !colLower.Contains("capacity") && !colLower.Contains("seat") && !colLower.Contains("count"))
                    {
                        continue; // необязательную колонку можно не заполнять
                    }
                    else if (colLower.Contains("capacity") || colLower.Contains("seat") || colLower.Contains("count") || colLower.Contains("places"))
                    {
                        valParam = $"@p{idx++}";
                        val = capacity ?? 50;
                    }
                    else if (!hasDefault && !isNullable)
                    {
                        // обязательная колонка без дефолта
                        valParam = $"@p{idx++}";
                        if (col.DataType is "int" or "bigint" or "smallint" or "decimal" or "numeric" or "float" or "money")
                            val = 0;
                        else if (col.DataType == "bit")
                            val = false;
                        else if (col.DataType is "datetime" or "datetime2" or "date")
                            val = DateTime.Now;
                        else
                            val = cleanName;
                    }

                    if (valParam != null)
                    {
                        colNames.Add($"[{col.Name}]");
                        paramNames.Add(valParam);
                        parameters.Add(valParam.TrimStart('@'), val);
                    }
                }

                if (colNames.Count == 0)
                {
                    // Таблица только с id (IDENTITY)
                    return await conn.QueryFirstAsync<int>(
                        "INSERT INTO dbo.Halls DEFAULT VALUES; SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        transaction: transaction);
                }

                var sql = $"INSERT INTO dbo.Halls ({string.Join(", ", colNames)}) VALUES ({string.Join(", ", paramNames)}); SELECT CAST(SCOPE_IDENTITY() AS INT);";
                int newId = await conn.QueryFirstAsync<int>(sql, parameters, transaction);
                hallCache[cleanName] = newId;
                return newId;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SessionImporter] Ошибка создания зала '{hallRaw}': {ex.Message}");
                return 0;
            }
        }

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

        private static async Task EnsureReleaseYearColumnAsync(SqlConnection connection)
        {
            try
            {
                await connection.ExecuteAsync(@"
                    IF COL_LENGTH('dbo.Movies', 'release_year') IS NULL
                        ALTER TABLE dbo.Movies ADD release_year INT NULL;");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[SessionImporter] release_year: " + ex.Message);
            }
        }

        private class ColumnInfo
        {
            public string Name { get; set; }
            public string DataType { get; set; }
            public string IsNullable { get; set; }
            public string DefaultValue { get; set; }
        }

        // ================== БЕЗОПАСНОЕ ЧТЕНИЕ ЯЧЕЕК ==================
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
                    if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return dt;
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

        private static int SafeGetInt(IXLCell cell)
        {
            if (cell == null || cell.IsEmpty()) return 0;
            try
            {
                if (cell.DataType == XLDataType.Number) return (int)cell.GetDouble();
                if (int.TryParse(cell.GetString()?.Trim(), out int i)) return i;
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
    }
}