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
    [Route("api/tickets")]
    public class TicketsController : ControllerBase
    {
        // GET api/tickets?search=...
        [HttpGet]
        public async Task<ActionResult<List<TicketEditItem>>> GetAll([FromQuery] string search = null)
        {
            var list = await TicketEditRepository.GetTicketsAsync(search);
            return Ok(list);
        }

        // GET api/tickets/by-user/{userId}
        [HttpGet("by-user/{userId:int}")]
        public async Task<ActionResult<List<UserTicketDto>>> GetByUser(int userId)
        {
            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT 
                    t.id AS TicketId,
                    o.order_number AS OrderNumber,
                    m.title AS MovieTitle,
                    h.name AS HallName,
                    s.session_date AS SessionDate,
                    s.start_time AS StartTime,
                    t.row_number AS RowNumber,
                    t.seat_number AS SeatNumber,
                    ISNULL(t.seat_type, N'Стандарт') AS SeatType,
                    t.price AS Price,
                    ISNULL(os.name, N'') AS StatusName,
                    o.purchase_datetime AS PurchaseDatetime
                FROM dbo.Tickets t
                JOIN dbo.Orders o ON o.id = t.order_id
                JOIN dbo.Sessions s ON s.id = o.session_id
                JOIN dbo.Movies m ON m.id = s.movie_id
                JOIN dbo.Halls h ON h.id = s.hall_id
                LEFT JOIN dbo.OrderStatuses os ON os.id = o.status_id
                WHERE o.user_id = @UserId
                ORDER BY o.purchase_datetime DESC, t.id";

            var list = (await connection.QueryAsync<UserTicketDto>(sql, new { UserId = userId })).ToList();
            return Ok(list);
        }

        // POST api/tickets
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] TicketSaveRequest req)
        {
            if (req == null) return BadRequest(new { error = "Пустой запрос." });

            try
            {
                await TicketEditRepository.AddTicketAsync(
                    req.OrderId, req.RowNumber, req.SeatNumber, req.SeatType, req.Price);
                return Ok();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // PUT api/tickets/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TicketSaveRequest req)
        {
            if (req == null) return BadRequest(new { error = "Пустой запрос." });

            try
            {
                await TicketEditRepository.UpdateTicketAsync(
                    id, req.RowNumber, req.SeatNumber, req.SeatType, req.Price);
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // DELETE api/tickets/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await TicketEditRepository.DeleteTicketAsync(id);
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class TicketSaveRequest
    {
        public int OrderId { get; set; }
        public int RowNumber { get; set; }
        public int SeatNumber { get; set; }
        public string SeatType { get; set; } = "Стандарт";
        public decimal Price { get; set; }
    }
}