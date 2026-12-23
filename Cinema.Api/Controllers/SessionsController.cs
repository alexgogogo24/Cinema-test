using Cinema;
using Cinema.Shared;
using Cinema.Shared.Cinema.Shared;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/sessions")]
    public class SessionsController : ControllerBase
    {
        [HttpGet("by-movie/{movieId:int}")]
        public async Task<ActionResult<List<SessionForBuyDto>>> GetByMovie(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    s.id AS Id,
                    m.title AS MovieTitle,
                    h.name AS HallName,
                    s.session_date AS SessionDate,
                    s.start_time AS StartTime,
                    ISNULL(s.base_price, 0) AS BasePrice,
                    ISNULL(s.vip_price, 0) AS VipPrice,
                    ISNULL(h.rows_count, 0) AS RowsCount,
                    ISNULL(h.seats_per_row, 0) AS SeatsPerRow,
                    ISNULL(h.vip_rows, 0) AS VipRows,
                    ISNULL(h.capacity, 0) AS Capacity
                FROM dbo.Sessions s
                JOIN dbo.Movies m ON m.id = s.movie_id
                JOIN dbo.Halls h ON h.id = s.hall_id
                WHERE s.movie_id = @MovieId
                ORDER BY s.session_date, s.start_time";

            var list = (await connection.QueryAsync<SessionForBuyDto>(sql, new { MovieId = movieId })).ToList();
            return Ok(list);
        }

        [HttpGet("{sessionId:int}/occupied-seats")]
        public async Task<ActionResult<List<OccupiedSeatDto>>> GetOccupiedSeats(int sessionId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT t.row_number AS RowNumber, t.seat_number AS SeatNumber
                FROM dbo.Tickets t
                JOIN dbo.Orders o ON o.id = t.order_id
                WHERE o.session_id = @SessionId";

            var list = (await connection.QueryAsync<OccupiedSeatDto>(sql, new { SessionId = sessionId })).ToList();
            return Ok(list);
        }
        // GET api/sessions/by-id/5
        [HttpGet("by-id/{id:int}")]
        public async Task<ActionResult<SessionEditItem>> GetById(int id)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
        SELECT 
            s.id AS Id,
            s.movie_id AS MovieId,
            m.title AS MovieTitle,
            s.hall_id AS HallId,
            h.name AS HallName,
            s.session_date AS SessionDate,
            s.start_time AS StartTime,
            ISNULL(s.base_price, 0) AS BasePrice,
            ISNULL(s.vip_price, 0) AS VipPrice
        FROM dbo.Sessions s
        JOIN dbo.Movies m ON m.id = s.movie_id
        JOIN dbo.Halls h ON h.id = s.hall_id
        WHERE s.id = @Id";

            var item = await connection.QueryFirstOrDefaultAsync<SessionEditItem>(sql, new { Id = id });
            if (item == null) return NotFound();
            return Ok(item);
        }

        // POST api/sessions
        [HttpPost]
        public async Task<ActionResult<SessionEditItem>> Create([FromBody] SessionSaveRequest req)
        {
            if (req == null || req.MovieId <= 0 || req.HallId <= 0)
                return BadRequest(new { error = "Не указан фильм или зал." });

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            var existing = await connection.QueryFirstOrDefaultAsync<int?>(@"
        SELECT id FROM dbo.Sessions
        WHERE movie_id = @MovieId AND hall_id = @HallId
          AND CAST(session_date AS date) = @Date AND start_time = @Time",
                new { req.MovieId, req.HallId, Date = req.SessionDate.Date, Time = req.StartTime });

            if (existing.HasValue)
                return Conflict(new { error = "Сеанс с таким фильмом, залом, датой и временем уже существует." });

            int newId = await connection.QueryFirstAsync<int>(@"
        INSERT INTO dbo.Sessions (movie_id, hall_id, session_date, start_time, base_price, vip_price)
        VALUES (@MovieId, @HallId, @SessionDate, @StartTime, @BasePrice, @VipPrice);
        SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new
                {
                    req.MovieId,
                    req.HallId,
                    SessionDate = req.SessionDate.Date,
                    req.StartTime,
                    req.BasePrice,
                    req.VipPrice
                });

            var created = await connection.QueryFirstAsync<SessionEditItem>(@"
        SELECT 
            s.id AS Id,
            s.movie_id AS MovieId,
            m.title AS MovieTitle,
            s.hall_id AS HallId,
            h.name AS HallName,
            s.session_date AS SessionDate,
            s.start_time AS StartTime,
            ISNULL(s.base_price, 0) AS BasePrice,
            ISNULL(s.vip_price, 0) AS VipPrice
        FROM dbo.Sessions s
        JOIN dbo.Movies m ON m.id = s.movie_id
        JOIN dbo.Halls h ON h.id = s.hall_id
        WHERE s.id = @Id", new { Id = newId });

            return Ok(created);
        }

        // PUT api/sessions/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] SessionSaveRequest req)
        {
            if (req == null || req.HallId <= 0)
                return BadRequest(new { error = "Не указан зал." });

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            var exists = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM dbo.Sessions WHERE id = @Id", new { Id = id });

            if (exists == 0) return NotFound();

            var duplicate = await connection.QueryFirstOrDefaultAsync<int?>(@"
        SELECT id FROM dbo.Sessions
        WHERE movie_id = @MovieId AND hall_id = @HallId
          AND CAST(session_date AS date) = @Date AND start_time = @Time
          AND id <> @Id",
                new { req.MovieId, req.HallId, Date = req.SessionDate.Date, Time = req.StartTime, Id = id });

            if (duplicate.HasValue)
                return Conflict(new { error = "Такой сеанс уже существует." });

            await connection.ExecuteAsync(@"
        UPDATE dbo.Sessions
        SET movie_id = @MovieId,
            hall_id = @HallId,
            session_date = @SessionDate,
            start_time = @StartTime,
            base_price = @BasePrice,
            vip_price = @VipPrice
        WHERE id = @Id",
                new
                {
                    Id = id,
                    req.MovieId,
                    req.HallId,
                    SessionDate = req.SessionDate.Date,
                    req.StartTime,
                    req.BasePrice,
                    req.VipPrice
                });

            return NoContent();
        }

        // DELETE api/sessions/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                // Удаляем билеты, связанные с сеансом (через заказы)
                await connection.ExecuteAsync(@"
            DELETE FROM dbo.Tickets
            WHERE order_id IN (SELECT id FROM dbo.Orders WHERE session_id = @SessionId)",
                    new { SessionId = id }, transaction);

                await connection.ExecuteAsync(
                    "DELETE FROM dbo.Orders WHERE session_id = @SessionId",
                    new { SessionId = id }, transaction);

                await connection.ExecuteAsync(
                    "DELETE FROM dbo.Sessions WHERE id = @Id",
                    new { Id = id }, transaction);

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            return NoContent();
        }
        [HttpGet("manage/by-movie/{movieId:int}")]
        public async Task<ActionResult<List<SessionEditItem>>> GetForEditByMovie(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
        SELECT 
            s.id AS Id,
            s.movie_id AS MovieId,
            m.title AS MovieTitle,
            s.hall_id AS HallId,
            h.name AS HallName,
            s.session_date AS SessionDate,
            s.start_time AS StartTime,
            ISNULL(s.base_price, 0) AS BasePrice,
            ISNULL(s.vip_price, 0) AS VipPrice
        FROM dbo.Sessions s
        JOIN dbo.Movies m ON m.id = s.movie_id
        JOIN dbo.Halls h ON h.id = s.hall_id
        WHERE s.movie_id = @MovieId
        ORDER BY s.session_date, s.start_time";

            var list = (await connection.QueryAsync<SessionEditItem>(sql, new { MovieId = movieId })).ToList();
            return Ok(list);
        }
    }
}