using Cinema.Cinema;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public class MovieEditModel
    {
        public int Id { get; set; }
        public string OriginalTitle { get; set; }
        public string Title { get; set; }
        public string Genres { get; set; }
        public int DurationMin { get; set; }
        public int? ReleaseYear { get; set; }
        public string Description { get; set; }
        public string PosterUrl { get; set; }
        public string AgeRating { get; set; }
        public string Director { get; set; }
        public string CastList { get; set; }
        public decimal? AvgRating { get; set; }
    }

    public class MovieSelectionItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public override string ToString() => Title;
    }

    public static class MovieEditService
    {
        private const string ExcelFileName = "Cinema_Movies_Sessions_import.xlsx";

        /// <summary>
        /// Список фильмов для выпадающего списка выбора.
        /// </summary>
        public static async Task<List<MovieSelectionItem>> GetMoviesForSelectionAsync()
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT id AS Id, title AS Title 
                FROM dbo.Movies 
                ORDER BY title";

            return (await connection.QueryAsync<MovieSelectionItem>(sql)).ToList();
        }

        /// <summary>
        /// Загружает полные данные фильма по id для редактирования.
        /// </summary>
        public static async Task<MovieEditModel> GetMovieForEditAsync(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    m.id AS Id,
                    m.title AS Title,
                    m.title AS OriginalTitle,
                    m.duration_min AS DurationMin,
                    m.release_year AS ReleaseYear,
                    m.description AS Description,
                    m.poster_url AS PosterUrl,
                    m.age_rating AS AgeRating,
                    m.director AS Director,
                    m.cast_list AS CastList,
                    m.avg_rating AS AvgRating,
                    ISNULL(STUFF((
                        SELECT DISTINCT N'; ' + g.name
                        FROM dbo.MovieGenres mg
                        JOIN dbo.Genres g ON g.id = mg.genre_id
                        WHERE mg.movie_id = m.id
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), N'') AS Genres
                FROM dbo.Movies m
                WHERE m.id = @Id";

            return await connection.QueryFirstOrDefaultAsync<MovieEditModel>(sql, new { Id = movieId });
        }

        /// <summary>
        /// Сохраняет изменения фильма в БД (dbo.Movies, dbo.Genres, dbo.MovieGenres) 
        /// и синхронизирует соответствующую строку в Cinema_Movies_Sessions_import.xlsx.
        /// </summary>
        public static async Task SaveMovieAsync(MovieEditModel model)
        {
            if (model == null || model.Id <= 0)
                throw new InvalidOperationException("Не выбран фильм для сохранения.");

            if (string.IsNullOrWhiteSpace(model.Title))
                throw new InvalidOperationException("Название фильма не может быть пустым.");

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Обновляем dbo.Movies
                await connection.ExecuteAsync(@"
                    UPDATE dbo.Movies
                    SET title = @Title,
                        duration_min = @DurationMin,
                        description = @Description,
                        release_year = @ReleaseYear
                    WHERE id = @Id",
                    new
                    {
                        Id = model.Id,
                        Title = model.Title.Trim(),
                        DurationMin = model.DurationMin,
                        Description = model.Description ?? string.Empty,
                        ReleaseYear = model.ReleaseYear
                    }, transaction);

                // 2. Обновляем жанры (dbo.Genres + dbo.MovieGenres)
                if (!string.IsNullOrWhiteSpace(model.Genres))
                {
                    var genreNames = model.Genres
                        .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    // Удаляем старые привязки жанров у фильма
                    await connection.ExecuteAsync(
                        "DELETE FROM dbo.MovieGenres WHERE movie_id = @MovieId",
                        new { MovieId = model.Id }, transaction);

                    foreach (var genreName in genreNames)
                    {
                        var existingGenreId = await connection.QueryFirstOrDefaultAsync<int?>(
                            "SELECT id FROM dbo.Genres WHERE LOWER(name) = LOWER(@Name)",
                            new { Name = genreName }, transaction);

                        int genreId;
                        if (existingGenreId.HasValue)
                        {
                            genreId = existingGenreId.Value;
                        }
                        else
                        {
                            genreId = await connection.QueryFirstAsync<int>(@"
                                INSERT INTO dbo.Genres (name) VALUES (@Name);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                new { Name = genreName }, transaction);
                        }

                        await connection.ExecuteAsync(@"
                            IF NOT EXISTS (SELECT 1 FROM dbo.MovieGenres WHERE movie_id = @MovieId AND genre_id = @GenreId)
                                INSERT INTO dbo.MovieGenres (movie_id, genre_id) VALUES (@MovieId, @GenreId)",
                            new { MovieId = model.Id, GenreId = genreId }, transaction);
                    }
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // 3. Синхронизируем строку в Excel (не блокируя успешное сохранение в БД при ошибке файла)
            try
            {
                await Task.Run(() => UpdateExcelRow(model));
            }
            catch (IOException ex)
            {
                Debug.WriteLine("[MovieEditService] Excel занят: " + ex.Message);
                throw new IOException(
                    "Изменения сохранены в БД, но файл Excel занят (закройте его в Microsoft Excel). " + ex.Message, ex);
            }
        }

        private static void UpdateExcelRow(MovieEditModel model)
        {
            var excelPath = FindExcelFile();
            if (string.IsNullOrWhiteSpace(excelPath) || !File.Exists(excelPath))
                return;

            using var workbook = new XLWorkbook(excelPath);
            var ws = workbook.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

            string searchTitle = !string.IsNullOrWhiteSpace(model.OriginalTitle)
                ? model.OriginalTitle.Trim()
                : model.Title.Trim();

            int targetRow = -1;

            for (int row = 2; row <= lastRow; row++)
            {
                var cellTitle = ws.Cell(row, 1).GetString()?.Trim();
                if (string.Equals(cellTitle, searchTitle, StringComparison.OrdinalIgnoreCase))
                {
                    targetRow = row;
                    break;
                }
            }

            if (targetRow == -1) return;

            // Колонки Excel со скриншота:
            // 1 - Название фильма
            // 2 - Жанры (через ;)
            // 3 - Длительность (мин)
            // 6 - Описание
            ws.Cell(targetRow, 1).Value = model.Title.Trim();
            ws.Cell(targetRow, 2).Value = FormatGenresForExcel(model.Genres);
            ws.Cell(targetRow, 3).Value = model.DurationMin;
            ws.Cell(targetRow, 6).Value = model.Description ?? string.Empty;

            workbook.Save();
        }

        private static string FormatGenresForExcel(string genres)
        {
            if (string.IsNullOrWhiteSpace(genres)) return string.Empty;

            var parts = genres
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return string.Join("; ", parts);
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
    }
}