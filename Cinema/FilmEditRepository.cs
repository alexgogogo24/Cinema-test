using Cinema.Cinema;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public class FilmEditItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public decimal? AvgRating { get; set; }
        public int? ReleaseYear { get; set; }
        public string Genres { get; set; }
    }

    public static class FilmEditRepository
    {
        public static async Task<List<FilmEditItem>> GetFilmsAsync(string search = null)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await EnsureReleaseYearColumnAsync(connection);

            const string sql = @"
                SELECT 
                    m.id AS Id,
                    m.title AS Title,
                    ISNULL(m.duration_min, 0) AS DurationMin,
                    m.age_rating AS AgeRating,
                    m.avg_rating AS AvgRating,
                    m.release_year AS ReleaseYear,
                    ISNULL(STUFF((
                        SELECT DISTINCT N', ' + g.name
                        FROM dbo.MovieGenres mg
                        JOIN dbo.Genres g ON g.id = mg.genre_id
                        WHERE mg.movie_id = m.id
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), N'') AS Genres
                FROM dbo.Movies m
                ORDER BY ISNULL(m.release_year, 0) DESC, m.title";

            List<FilmEditItem> list;
            try
            {
                list = (await connection.QueryAsync<FilmEditItem>(sql)).ToList();
            }
            catch
            {
                const string simpleSql = @"
                    SELECT 
                        id AS Id,
                        title AS Title,
                        ISNULL(duration_min, 0) AS DurationMin,
                        age_rating AS AgeRating,
                        avg_rating AS AvgRating,
                        release_year AS ReleaseYear,
                        N'' AS Genres
                    FROM dbo.Movies
                    ORDER BY title";
                list = (await connection.QueryAsync<FilmEditItem>(simpleSql)).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(f =>
                    !string.IsNullOrWhiteSpace(f.Title) &&
                    f.Title.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            return list;
        }

        public static async Task DeleteFilmAsync(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            var tables = (await connection.QueryAsync<string>("SELECT name FROM sys.tables"))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                if (tables.Contains("Tickets") && tables.Contains("Sessions"))
                {
                    await connection.ExecuteAsync(@"
                        DELETE FROM dbo.Tickets 
                        WHERE session_id IN (SELECT id FROM dbo.Sessions WHERE movie_id = @MovieId)",
                        new { MovieId = movieId }, transaction);
                }

                if (tables.Contains("Reviews"))
                {
                    await connection.ExecuteAsync(
                        "DELETE FROM dbo.Reviews WHERE movie_id = @MovieId",
                        new { MovieId = movieId }, transaction);
                }

                if (tables.Contains("Sessions"))
                {
                    await connection.ExecuteAsync(
                        "DELETE FROM dbo.Sessions WHERE movie_id = @MovieId",
                        new { MovieId = movieId }, transaction);
                }

                if (tables.Contains("MovieGenres"))
                {
                    await connection.ExecuteAsync(
                        "DELETE FROM dbo.MovieGenres WHERE movie_id = @MovieId",
                        new { MovieId = movieId }, transaction);
                }

                await connection.ExecuteAsync(
                    "DELETE FROM dbo.Movies WHERE id = @MovieId",
                    new { MovieId = movieId }, transaction);

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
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
                Debug.WriteLine("[FilmEditRepository] release_year: " + ex.Message);
            }
        }
    }
}