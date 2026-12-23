using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Dapper;
using Microsoft.Data.SqlClient;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/reviews")]
    public class ReviewsController : ControllerBase
    {
        // GET api/reviews/by-user/2
        [HttpGet("by-user/{userId:int}")]
        public async Task<ActionResult<List<ReviewDto>>> GetByUser(int userId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    r.id AS Id,
                    r.user_id AS UserId,
                    u.login AS UserLogin,
                    r.movie_id AS MovieId,
                    m.title AS MovieTitle,
                    r.order_id AS OrderId,
                    r.rating AS Rating,
                    ISNULL(r.review_text, N'') AS ReviewText,
                    r.review_datetime AS ReviewDatetime
                FROM dbo.Reviews r
                JOIN dbo.Users u ON u.id = r.user_id
                JOIN dbo.Movies m ON m.id = r.movie_id
                WHERE r.user_id = @UserId
                ORDER BY r.review_datetime DESC";

            var list = (await connection.QueryAsync<ReviewDto>(sql, new { UserId = userId })).ToList();
            return Ok(list);
        }

        // GET api/reviews/by-movie/1
        [HttpGet("by-movie/{movieId:int}")]
        public async Task<ActionResult<List<ReviewDto>>> GetByMovie(int movieId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    r.id AS Id,
                    r.user_id AS UserId,
                    u.login AS UserLogin,
                    r.movie_id AS MovieId,
                    m.title AS MovieTitle,
                    r.order_id AS OrderId,
                    r.rating AS Rating,
                    ISNULL(r.review_text, N'') AS ReviewText,
                    r.review_datetime AS ReviewDatetime
                FROM dbo.Reviews r
                JOIN dbo.Users u ON u.id = r.user_id
                JOIN dbo.Movies m ON m.id = r.movie_id
                WHERE r.movie_id = @MovieId
                ORDER BY r.review_datetime DESC";

            var list = (await connection.QueryAsync<ReviewDto>(sql, new { MovieId = movieId })).ToList();
            return Ok(list);
        }

        // POST api/reviews
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] CreateReviewRequest req)
        {
            if (req == null || req.UserId <= 0 || req.MovieId <= 0)
                return BadRequest(new { error = "Не указан пользователь или фильм." });

            if (req.Rating < 1 || req.Rating > 5)
                return BadRequest(new { error = "Оценка должна быть от 1 до 5." });

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            await connection.ExecuteAsync(@"
                INSERT INTO dbo.Reviews (user_id, movie_id, order_id, rating, review_text, review_datetime)
                VALUES (@UserId, @MovieId, @OrderId, @Rating, @ReviewText, GETDATE())",
                new
                {
                    UserId = req.UserId,
                    MovieId = req.MovieId,
                    OrderId = req.OrderId,
                    Rating = req.Rating,
                    ReviewText = req.ReviewText ?? ""
                });

            return Ok(new { message = "Отзыв добавлен." });
        }
    }
}