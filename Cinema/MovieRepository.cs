using Cinema.Cinema;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema
{
    public class MovieCatalogItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string PosterUrl { get; set; }
        public string Genres { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public decimal? AvgRating { get; set; }
    }

    public class MovieDetailsDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int DurationMin { get; set; }
        public string AgeRating { get; set; }
        public string Director { get; set; }
        public string CastList { get; set; }
        public string Description { get; set; }
        public string PosterUrl { get; set; }
        public decimal? AvgRating { get; set; }
        public string Genres { get; set; }
        public List<SessionInfoDto> Sessions { get; set; } = new List<SessionInfoDto>();
    }

    public class SessionInfoDto
    {
        public int Id { get; set; }
        public string HallName { get; set; }
        public DateTime SessionDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public decimal BasePrice { get; set; }
        public decimal VipPrice { get; set; }
    }

    public static class MovieRepository
    {
        public static async Task<List<MovieCatalogItem>> GetCatalogMoviesAsync()
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string fullSql = @"
                SELECT 
                    m.id AS Id,
                    m.title AS Title,
                    m.poster_url AS PosterUrl,
                    m.duration_min AS DurationMin,
                    m.age_rating AS AgeRating,
                    m.avg_rating AS AvgRating,
                    ISNULL(STUFF((
                        SELECT DISTINCT N', ' + g.name
                        FROM dbo.MovieGenres mg
                        JOIN dbo.Genres g ON g.id = mg.genre_id
                        WHERE mg.movie_id = m.id
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), N'') AS Genres
                FROM dbo.Movies m
                ORDER BY m.id";

            try
            {
                return (await connection.QueryAsync<MovieCatalogItem>(fullSql)).ToList();
            }
            catch
            {
                // Запасной вариант: если таблиц Genres/MovieGenres нет или ошибка в них —
                // читаем хотя бы сами фильмы
                const string simpleSql = @"
                    SELECT 
                        id AS Id,
                        title AS Title,
                        poster_url AS PosterUrl,
                        duration_min AS DurationMin,
                        age_rating AS AgeRating,
                        avg_rating AS AvgRating,
                        N'' AS Genres
                    FROM dbo.Movies
                    ORDER BY id";

                return (await connection.QueryAsync<MovieCatalogItem>(simpleSql)).ToList();
            }
        }

        public static async Task<MovieDetailsDto> GetMovieDetailsAsync(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string movieSql = @"
                SELECT 
                    m.id AS Id,
                    m.title AS Title,
                    m.duration_min AS DurationMin,
                    m.age_rating AS AgeRating,
                    m.director AS Director,
                    m.cast_list AS CastList,
                    m.description AS Description,
                    m.poster_url AS PosterUrl,
                    m.avg_rating AS AvgRating,
                    ISNULL(STUFF((
                        SELECT DISTINCT N', ' + g.name
                        FROM dbo.MovieGenres mg
                        JOIN dbo.Genres g ON g.id = mg.genre_id
                        WHERE mg.movie_id = m.id
                        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), N'') AS Genres
                FROM dbo.Movies m
                WHERE m.id = @Id";

            MovieDetailsDto movie = null;
            try
            {
                movie = await connection.QueryFirstOrDefaultAsync<MovieDetailsDto>(movieSql, new { Id = movieId });
            }
            catch
            {
                const string simpleMovieSql = @"
                    SELECT 
                        id AS Id,
                        title AS Title,
                        duration_min AS DurationMin,
                        age_rating AS AgeRating,
                        director AS Director,
                        cast_list AS CastList,
                        description AS Description,
                        poster_url AS PosterUrl,
                        avg_rating AS AvgRating,
                        N'' AS Genres
                    FROM dbo.Movies
                    WHERE id = @Id";
                movie = await connection.QueryFirstOrDefaultAsync<MovieDetailsDto>(simpleMovieSql, new { Id = movieId });
            }

            if (movie == null) return null;

            const string sessionsSql = @"
                SELECT 
                    s.id AS Id,
                    h.name AS HallName,
                    s.session_date AS SessionDate,
                    s.start_time AS StartTime,
                    s.base_price AS BasePrice,
                    s.vip_price AS VipPrice
                FROM dbo.Sessions s
                JOIN dbo.Halls h ON h.id = s.hall_id
                WHERE s.movie_id = @MovieId
                ORDER BY s.session_date, s.start_time";

            try
            {
                movie.Sessions = (await connection.QueryAsync<SessionInfoDto>(sessionsSql, new { MovieId = movieId })).ToList();
            }
            catch
            {
                movie.Sessions = new List<SessionInfoDto>();
            }

            return movie;
        }
    }
}