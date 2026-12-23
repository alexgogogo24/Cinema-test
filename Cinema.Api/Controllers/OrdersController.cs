using System;
using System.Collections.Generic;
using System.Data;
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
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest req)
        {
            if (req == null || req.UserId <= 0 || req.SessionId <= 0)
                return BadRequest(new { error = "Не указан пользователь или сеанс." });

            if (req.Seats == null || req.Seats.Count == 0)
                return BadRequest(new { error = "Не выбрано ни одного места." });

            if (string.IsNullOrWhiteSpace(req.PaymentMethodName))
                return BadRequest(new { error = "Не указан способ оплаты." });

            using var connection = new SqlConnection(DbConnectionFactory.ConnectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Данные сеанса и зала (для расчёта цены и проверки VIP-рядов)
                var session = await connection.QueryFirstOrDefaultAsync<SessionInfoRow>(@"
                    SELECT 
                        s.id AS Id,
                        ISNULL(s.base_price, 0) AS BasePrice,
                        ISNULL(s.vip_price, 0) AS VipPrice,
                        ISNULL(h.rows_count, 0) AS RowsCount,
                        ISNULL(h.vip_rows, 0) AS VipRows
                    FROM dbo.Sessions s
                    JOIN dbo.Halls h ON h.id = s.hall_id
                    WHERE s.id = @SessionId",
                    new { SessionId = req.SessionId }, transaction);

                if (session == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { error = "Сеанс не найден." });
                }

                // 2. Проверяем, что все места свободны, и считаем сумму
                decimal total = 0;
                var seatRows = new List<(int Row, int Seat, string Type, decimal Price)>();

                foreach (var seat in req.Seats)
                {
                    var occupied = await connection.ExecuteScalarAsync<int>(@"
                        SELECT COUNT(1)
                        FROM dbo.Tickets t
                        JOIN dbo.Orders o ON o.id = t.order_id
                        WHERE o.session_id = @SessionId
                          AND t.row_number = @Row
                          AND t.seat_number = @Seat",
                        new { SessionId = req.SessionId, Row = seat.RowNumber, Seat = seat.SeatNumber },
                        transaction);

                    if (occupied > 0)
                    {
                        await transaction.RollbackAsync();
                        return Conflict(new
                        {
                            error = $"Место ряд {seat.RowNumber}, место {seat.SeatNumber} уже занято."
                        });
                    }

                    bool isVip = session.VipRows > 0 && seat.RowNumber > (session.RowsCount - session.VipRows);
                    decimal price = isVip ? session.VipPrice : session.BasePrice;
                    if (price <= 0) price = session.BasePrice;

                    string seatType = isVip ? "VIP" : (string.IsNullOrWhiteSpace(seat.SeatType) ? "Стандарт" : seat.SeatType);

                    seatRows.Add((seat.RowNumber, seat.SeatNumber, seatType, price));
                    total += price;
                }

                // 3. Справочники: способ оплаты и статус
                int paymentMethodId = await EnsureLookupAsync(connection, transaction, "PaymentMethods", req.PaymentMethodName);
                string statusName = string.IsNullOrWhiteSpace(req.StatusName) ? "Оплачен" : req.StatusName;
                int statusId = await EnsureLookupAsync(connection, transaction, "OrderStatuses", statusName);

                // 4. Номер заказа: ORD-ГОД-XXX
                int maxNum = await connection.ExecuteScalarAsync<int>(@"
                    SELECT ISNULL(MAX(TRY_CAST(
                        SUBSTRING(order_number,
                            LEN(order_number) - CHARINDEX('-', REVERSE(order_number)) + 2,
                            10) AS INT)), 700)
                    FROM dbo.Orders
                    WHERE order_number LIKE 'ORD-%'",
                    transaction: transaction);

                string orderNumber = $"ORD-{DateTime.Now.Year}-{maxNum + 1:D3}";

                // 5. Вставка заказа
                int orderId = await connection.QueryFirstAsync<int>(@"
                    INSERT INTO dbo.Orders 
                        (order_number, user_id, buyer_email, session_id, payment_method_id, status_id,
                         processed_by_user_id, purchase_datetime, ticket_count, total_amount)
                    VALUES 
                        (@OrderNumber, @UserId, @BuyerEmail, @SessionId, @PaymentMethodId, @StatusId,
                         NULL, GETDATE(), @TicketCount, @TotalAmount);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new
                    {
                        OrderNumber = orderNumber,
                        UserId = req.UserId,
                        BuyerEmail = string.IsNullOrWhiteSpace(req.BuyerEmail) ? null : req.BuyerEmail.Trim(),
                        SessionId = req.SessionId,
                        PaymentMethodId = paymentMethodId,
                        StatusId = statusId,
                        TicketCount = seatRows.Count,
                        TotalAmount = total
                    }, transaction);

                // 6. Вставка билетов
                foreach (var seat in seatRows)
                {
                    await connection.ExecuteAsync(@"
                        INSERT INTO dbo.Tickets (order_id, row_number, seat_number, seat_type, price)
                        VALUES (@OrderId, @RowNumber, @SeatNumber, @SeatType, @Price)",
                        new
                        {
                            OrderId = orderId,
                            RowNumber = seat.Row,
                            SeatNumber = seat.Seat,
                            SeatType = seat.Type,
                            Price = seat.Price
                        }, transaction);
                }

                await transaction.CommitAsync();

                return Ok(new CreateOrderResponse
                {
                    OrderId = orderId,
                    OrderNumber = orderNumber,
                    TicketCount = seatRows.Count,
                    TotalAmount = total,
                    Message = "Заказ успешно создан."
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { error = "Ошибка создания заказа: " + ex.Message });
            }
        }

        private static async Task<int> EnsureLookupAsync(SqlConnection conn, IDbTransaction tx, string table, string name)
        {
            var existing = await conn.QueryFirstOrDefaultAsync<int?>(
                $"SELECT TOP 1 id FROM dbo.[{table}] WHERE LOWER(name) = LOWER(@Name)",
                new { Name = name }, tx);

            if (existing.HasValue) return existing.Value;

            return await conn.QueryFirstAsync<int>($@"
                INSERT INTO dbo.[{table}] (name) VALUES (@Name);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new { Name = name }, tx);
        }

        private class SessionInfoRow
        {
            public int Id { get; set; }
            public decimal BasePrice { get; set; }
            public decimal VipPrice { get; set; }
            public int RowsCount { get; set; }
            public int VipRows { get; set; }
        }
    }
}